using DotNetCore.EventBus.Infrastructure.Models;
using DotNetCore.EventBus.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SqlSugar;

namespace DotNetCore.EventBus.Host;

/// <summary>
/// 重试策略：根据「已尝试次数」返回下一次重试的间隔。
/// 重试间隔以分钟为单位、按逗号分隔配置（如 "5,10,30"），数组长度即重试次数。
/// 优先读取数据库 eventbus_config 配置，未配置时回退到 EventBus:RetryIntervals。
/// </summary>
public interface IRetryPolicy
{
    /// <summary>
    /// 获取下一次重试间隔；返回 null 表示不再重试。
    /// </summary>
    /// <param name="retriesDone">已完成的重试次数（0 表示还没重试过，处于首次处理失败）</param>
    /// <param name="ct"></param>
    Task<TimeSpan?> GetNextRetryDelayAsync(int retriesDone, CancellationToken ct = default);
}

/// <summary>
/// 默认重试策略实现（带本地缓存，避免每条消息都查库）
/// </summary>
public sealed class RetryPolicy : IRetryPolicy
{
    private static readonly int[] DefaultIntervals = new[] { 5, 10, 30 };
    private static readonly TimeSpan CacheDuration = TimeSpan.FromSeconds(60);

    private readonly ISqlSugarClient _db;
    private readonly EventbusOptions _options;
    private readonly ILogger<RetryPolicy> _logger;
    private readonly SemaphoreSlim _sync = new(1, 1);

    private int[] _intervals = Array.Empty<int>();
    private DateTime _cacheExpireTime = DateTime.MinValue;

    public RetryPolicy(ISqlSugarClient db, IOptions<EventbusOptions> options, ILogger<RetryPolicy> logger)
    {
        _db = db;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<TimeSpan?> GetNextRetryDelayAsync(int retriesDone, CancellationToken ct = default)
    {
        var intervals = await GetIntervalsAsync(ct);
        // retriesDone 为已完成的重试次数：首次处理失败（0 次重试）取 intervals[0]，
        // 已重试 1 次则下一次取 intervals[1]，以此类推；达到配置数量说明重试次数已用尽。
        if (retriesDone < 0 || retriesDone >= intervals.Length)
        {
            return null;
        }
        return TimeSpan.FromMinutes(intervals[retriesDone]);
    }

    private async Task<int[]> GetIntervalsAsync(CancellationToken ct)
    {
        if (_intervals.Length > 0 && DateTime.Now < _cacheExpireTime)
        {
            return _intervals;
        }

        await _sync.WaitAsync(ct);
        try
        {
            if (_intervals.Length > 0 && DateTime.Now < _cacheExpireTime)
            {
                return _intervals;
            }

            var parsed = await LoadFromDatabaseAsync(ct);
            if (parsed == null || parsed.Length == 0)
            {
                parsed = ParseIntervals(_options.RetryIntervals);
            }
            if (parsed == null || parsed.Length == 0)
            {
                parsed = DefaultIntervals;
            }

            _intervals = parsed;
            _cacheExpireTime = DateTime.Now.Add(CacheDuration);
            return _intervals;
        }
        finally
        {
            _sync.Release();
        }
    }

    private async Task<int[]?> LoadFromDatabaseAsync(CancellationToken ct)
    {
        try
        {
            var config = await _db.CopyNew().Queryable<EventbusConfig>()
                .OrderBy(x => x.Id)
                .FirstAsync();
            if (config == null)
            {
                return null;
            }
            return ParseIntervals(config.RetryInterval);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "【事件总线重试服务】读取数据库重试配置失败，回退到 EventBus:RetryIntervals");
            return null;
        }
    }

    private static int[]? ParseIntervals(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }
        var parts = value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var result = new List<int>(parts.Length);
        foreach (var part in parts)
        {
            if (int.TryParse(part, out var minutes) && minutes > 0)
            {
                result.Add(minutes);
            }
        }
        return result.Count > 0 ? result.ToArray() : null;
    }
}
