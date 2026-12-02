namespace DotNetCore.EventBus.Infrastructure.Abstractions;

public class ConsumerResult
{
    public string EventId { get; set; }
    public string Topic { get; set; }
    public string Message { get; set; }
}
