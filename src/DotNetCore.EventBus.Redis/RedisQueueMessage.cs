namespace DotNetCore.EventBus.Redis;

/// <summary>
/// Redis 队列中的消息体（双写模式下由发布端写入）
/// </summary>
public class RedisQueueMessage
{
    public string EventId { get; set; } = string.Empty;

    public string EventCode { get; set; } = string.Empty;

    public string EventData { get; set; } = string.Empty;
}
