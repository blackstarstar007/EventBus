namespace DotNetCore.EventBus.Infrastructure.Abstractions;

public class ConsumerResult
{
    public string Topic { get; set; }
    public string Message { get; set; }
}
