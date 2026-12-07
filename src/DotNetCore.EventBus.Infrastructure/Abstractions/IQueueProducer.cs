namespace DotNetCore.EventBus.Infrastructure.Abstractions;

/// <summary>
/// 消息队列生产者：数据库落库后，将消息写入具体队列实现（Redis 等）。
/// 默认数据库模式使用空实现，不写队列。
/// </summary>
public interface IQueueProducer
{
    Task EnqueueAsync(string groupCode, string eventCode, string eventId, string eventData, CancellationToken ct = default);
}
