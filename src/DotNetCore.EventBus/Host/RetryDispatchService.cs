using DotNetCore.EventBus.Infrastructure.Abstractions;
using DotNetCore.EventBus.Infrastructure.Models;
using DotNetCore.EventBus.Infrastructure.Models.Enums;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SqlSugar;

namespace DotNetCore.EventBus.Host;

/// <summary>
/// 重试调度服务：扫描到达重试时间的失败消息，重新投递到队列。
/// - Default 模式：将状态重置为「未处理」，由数据库消费者重新认领；
/// - Redis 模式：重置状态后重新写入 Redis 队列。
/// 通过条件更新原子抢占待重试记录，避免多实例重复投递。
/// </summary>
public sealed class RetryDispatchService : BackgroundService
{
    private const string _serviceDesc = "【事件总线重试服务】";
    private const int BatchSize = 50;
    private static readonly TimeSpan _interval = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan _dispatchFailBackoff = TimeSpan.FromMinutes(1);

    private readonly ISqlSugarClient _db;
    private readonly IQueueProducer _queueProducer;
    private readonly ILogger<RetryDispatchService> _logger;

    public RetryDispatchService(
        ISqlSugarClient db,
        IQueueProducer queueProducer,
        ILogger<RetryDispatchService> logger)
    {
        _db = db;
        _queueProducer = queueProducer;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation($"{_serviceDesc}，3s后开始执行");
        try
        {
            await Task.Delay(3000, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await DispatchDueRetriesAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{_serviceDesc}，扫描待重试消息异常");
            }

            try
            {
                await Task.Delay(_interval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task DispatchDueRetriesAsync(CancellationToken ct)
    {
        var db = _db.CopyNew();
        var now = DateTime.Now;

        // 只查询已到重试时间且仍有重试机会的记录（重试机会用尽时 NextRetryTime 为空）
        var dueRecords = await db.Queryable<EventbusPublishMessageRecord>()
            .Where(x => x.Status == (int)EventStatusEnums.Failed
                && x.NextRetryTime != null
                && x.NextRetryTime <= now)
            .OrderBy(x => x.NextRetryTime)
            .Take(BatchSize)
            .ToListAsync(ct);
        if (dueRecords.Count == 0)
        {
            return;
        }

        // 事件编码 -> 分组编码，用于重新投递到对应分组的队列
        var eventCodes = dueRecords
            .Select(x => x.EventCode)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct()
            .ToList();
        var groupMap = new Dictionary<string, string>();
        if (eventCodes.Count > 0)
        {
            var registers = await db.Queryable<EventbusRegisterList>()
                .Where(x => eventCodes.Contains(x.EventCode))
                .ToListAsync(ct);
            foreach (var register in registers)
            {
                if (!string.IsNullOrWhiteSpace(register.EventCode) && !groupMap.ContainsKey(register.EventCode))
                {
                    groupMap[register.EventCode] = register.GroupCode;
                }
            }
        }

        foreach (var record in dueRecords)
        {
            if (ct.IsCancellationRequested)
            {
                break;
            }

            // 原子抢占：仅当仍为失败且已到重试时间时更新成功，避免多实例重复投递。
            // TryCount 表示已重试次数，在真正发起重试时 +1；首次处理不计数。
            var retriesDone = record.TryCount ?? 0;
            var retriesAfter = retriesDone + 1;
            var claimed = await db.Updateable<EventbusPublishMessageRecord>()
                .SetColumns(x => x.Status == (int)EventStatusEnums.Unprocessed)
                .SetColumns(x => x.ClaimToken == "")
                .SetColumns(x => x.ClaimExpireTime == null)
                .SetColumns(x => x.NextRetryTime == null)
                .SetColumns(x => x.TryCount == retriesAfter)
                .Where(x => x.Id == record.Id)
                .Where(x => x.Status == (int)EventStatusEnums.Failed)
                .Where(x => x.NextRetryTime != null && x.NextRetryTime <= now)
                .ExecuteCommandAsync(ct);
            if (claimed <= 0)
            {
                continue;
            }

            groupMap.TryGetValue(record.EventCode ?? string.Empty, out var groupCode);
            try
            {
                await _queueProducer.EnqueueAsync(groupCode, record.EventCode, record.EventId, record.EventData, ct);
                _logger.LogInformation($"{_serviceDesc}，已重新投递消息，EventId：{record.EventId}，分组：{groupCode}，已重试次数：{retriesAfter}");
            }
            catch (Exception ex)
            {
                // 投递失败：恢复为失败并回退重试计数（订阅应用并未被重试），稍后再次调度
                var reopenAt = now.Add(_dispatchFailBackoff);
                try
                {
                    await db.Updateable<EventbusPublishMessageRecord>()
                        .SetColumns(x => x.Status == (int)EventStatusEnums.Failed)
                        .SetColumns(x => x.NextRetryTime == reopenAt)
                        .SetColumns(x => x.TryCount == retriesDone)
                        .Where(x => x.Id == record.Id)
                        .ExecuteCommandAsync(ct);
                }
                catch (Exception revertEx)
                {
                    _logger.LogError(revertEx, $"{_serviceDesc}，恢复重试状态失败，EventId：{record.EventId}");
                }
                _logger.LogError(ex, $"{_serviceDesc}，重新投递消息失败，EventId：{record.EventId}");
            }
        }
    }
}
