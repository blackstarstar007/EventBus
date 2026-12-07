namespace DotNetCore.EventBus.Infrastructure.Abstractions;

public class ConsumerResult
{
    public string EventId { get; set; }
    public string Topic { get; set; }
    public string Message { get; set; }

    /// <summary>
    /// 队列回执句柄：Redis 模式下为原始队列消息，用于消费完成后确认删除
    /// </summary>
    public string ReceiptHandle { get; set; }
}
