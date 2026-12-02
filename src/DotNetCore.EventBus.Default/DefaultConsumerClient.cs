using DotNetCore.EventBus.Infrastructure.Abstractions;
using DotNetCore.EventBus.Infrastructure.Models;
using DotNetCore.EventBus.Infrastructure.Models.Enums;
using Microsoft.Extensions.Logging;
using SqlSugar;

namespace DotNetCore.EventBus.Default;

public class DefaultConsumerClient : IConsumerClient
{
    private readonly ILogger<DefaultConsumerClient> _logger;
    private readonly ISqlSugarClient _db;
    public DefaultConsumerClient(ILogger<DefaultConsumerClient> logger, ISqlSugarClient db)
    {
        _logger = logger;
        _db = db;
    }
    /// <summary>
    /// 启动消费者（开始监听/拉取消息）
    /// </summary>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    /// <exception cref="NotImplementedException"></exception>
    public Task StartAsync(CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    /// <summary>
    /// 停止消费者（优雅关闭，释放连接）
    /// </summary>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    /// <exception cref="NotImplementedException"></exception>
    public Task StopAsync(CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    /// <summary>
    /// 拉取消息
    /// </summary>
    /// <param name="topics"></param>
    /// <param name="num"></param>
    /// <param name="ct"></param>
    /// <returns></returns>
    public async Task<List<ConsumerResult>> Consume(List<string> topics, CancellationToken ct = default)
    {
        var messages = await _db.Queryable<EventbusPublishMessageRecord>()
            .Where(m => m.Status == (int)EventStatusEnums.Unprocessed && topics.Contains(m.EventCode))
            .OrderBy(m => m.CreatedTime)
            .Select(m=>new ConsumerResult
            {
                EventId = m.EventId,
                Topic = m.EventCode,
                Message = m.EventData
            })
            .Take(50) // 每次拉取 10 条，防止内存溢出
            .ToListAsync(ct);
        return messages;
    }

    /// <summary>
    /// 提交消息处理结果（确认消息已被处理，释放资源）
    /// </summary>
    /// <returns></returns>
    public Task Commit(CancellationToken ct = default)
    {
        // 释放资源
        return Task.CompletedTask;
    }
}
