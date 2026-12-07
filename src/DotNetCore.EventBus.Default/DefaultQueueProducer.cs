using DotNetCore.EventBus.Infrastructure.Abstractions;

namespace DotNetCore.EventBus.Default;

/// <summary>
/// 默认数据库模式的消息队列生产者：数据库队列无需写入外部队列，此处为空实现。
/// </summary>
public class DefaultQueueProducer : IQueueProducer
{
    public Task EnqueueAsync(string groupCode, string eventCode, string eventId, string eventData, CancellationToken ct = default)
    {
        return Task.CompletedTask;
    }
}
