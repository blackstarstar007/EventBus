using DotNetCore.EventBus.Infrastructure.Abstractions;
using DotNetCore.EventBus.Infrastructure.Models;
using DotNetCore.EventBus.Infrastructure.Models.Enums;
using DotNetCore.EventBus.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SqlSugar;

namespace DotNetCore.EventBus.Default;

public class DefaultQueueConsumer : IQueueConsumer
{
    private const int BatchSize = 50;

    private readonly ILogger<DefaultQueueConsumer> _logger;
    private readonly ISqlSugarClient _db;
    private readonly EventbusOptions _options;

    public DefaultQueueConsumer(ILogger<DefaultQueueConsumer> logger, ISqlSugarClient db, IOptions<EventbusOptions> options)
    {
        _logger = logger;
        _db = db;
        _options = options.Value;
    }

    /// <summary>
    /// 拉取并原子认领消息。
    /// 多实例同时消费时，通过条件更新 claim_token/claim_expire_time 保证同一条消息只会被一个实例认领。
    /// </summary>
    public async Task<List<ConsumerResult>> Consume(string groupCode, List<string> topics, CancellationToken ct = default)
    {
        if (topics == null || topics.Count == 0)
        {
            return new List<ConsumerResult>();
        }

        var db = _db.CopyNew();
        var now = DateTime.Now;
        var claimToken = Guid.NewGuid().ToString("N");
        var claimExpireTime = now.AddSeconds(_options.ClaimTimeoutSeconds > 0 ? _options.ClaimTimeoutSeconds : 120);

        // 1. 选出候选消息：未处理，且没有被其他实例有效认领
        var candidateIds = await db.Queryable<EventbusPublishMessageRecord>()
            .Where(m => m.Status == (int)EventStatusEnums.Unprocessed
                && topics.Contains(m.EventCode)
                && (m.ClaimExpireTime == null || m.ClaimExpireTime < now))
            .OrderBy(m => m.CreatedTime)
            .Take(BatchSize)
            .Select(m => m.Id)
            .ToListAsync(ct);
        if (candidateIds.Count == 0)
        {
            return new List<ConsumerResult>();
        }

        // 2. 原子认领：条件更新成功（影响行数）的消息才归本实例所有
        await db.Updateable<EventbusPublishMessageRecord>()
            .SetColumns(m => m.ClaimToken == claimToken)
            .SetColumns(m => m.ClaimExpireTime == claimExpireTime)
            .Where(m => candidateIds.Contains(m.Id))
            .Where(m => m.Status == (int)EventStatusEnums.Unprocessed)
            .Where(m => m.ClaimExpireTime == null || m.ClaimExpireTime < now)
            .ExecuteCommandAsync(ct);

        // 3. 只返回本实例成功认领的消息
        var messages = await db.Queryable<EventbusPublishMessageRecord>()
            .Where(m => m.ClaimToken == claimToken && m.Status == (int)EventStatusEnums.Unprocessed)
            .OrderBy(m => m.CreatedTime)
            .Select(m => new ConsumerResult
            {
                EventId = m.EventId,
                Topic = m.EventCode,
                Message = m.EventData
            })
            .ToListAsync(ct);
        return messages;
    }

    /// <summary>
    /// 提交消息处理结果（状态更新由处理器完成，此处无额外操作）
    /// </summary>
    public Task Commit(string groupCode, ConsumerResult result, CancellationToken ct = default)
    {
        return Task.CompletedTask;
    }
}
