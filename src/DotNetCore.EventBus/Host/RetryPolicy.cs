using DotNetCore.EventBus.Infrastructure.Options;
using Microsoft.Extensions.Options;

namespace DotNetCore.EventBus.Host;

/// <summary>
/// 重试策略：根据「已完成重试次数」返回下一次重试的间隔。
/// 重试间隔以分钟为单位、按逗号分隔配置（如 "5,10,30"），数组长度即重试次数。
/// 配置来源：EventBus:RetryIntervals（appsettings）。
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
/// 默认重试策略实现
/// </summary>
public sealed class RetryPolicy : IRetryPolicy
{
    private static readonly int[] DefaultIntervals = new[] { 5, 10, 30 };

    private readonly int[] _intervals;

    public RetryPolicy(IOptions<EventbusOptions> options)
    {
        _intervals = ParseIntervals(options.Value.RetryIntervals) ?? DefaultIntervals;
    }

    public Task<TimeSpan?> GetNextRetryDelayAsync(int retriesDone, CancellationToken ct = default)
    {
        // retriesDone 为已完成的重试次数：首次处理失败（0 次重试）取 intervals[0]，
        // 已重试 1 次则下一次取 intervals[1]，以此类推；达到配置数量说明重试次数已用尽。
        if (retriesDone < 0 || retriesDone >= _intervals.Length)
        {
            return Task.FromResult<TimeSpan?>(null);
        }
        return Task.FromResult<TimeSpan?>(TimeSpan.FromMinutes(_intervals[retriesDone]));
    }

    private static int[] ParseIntervals(string value)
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
