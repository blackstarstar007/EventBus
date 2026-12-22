using System.Text.Json;
using DotNetCore.EventBus.Infrastructure.Abstractions;
using DotNetCore.EventBus.Infrastructure.Options;
using DotNetCore.EventBus.Infrastructure.Redis;
using Microsoft.Extensions.Options;

namespace DotNetCore.EventBus.Redis;

/// <summary>
/// Redis 队列生产者：消息落库后写入 Redis 队列（双写模式）
/// </summary>
public class RedisQueueProducer : IQueueProducer
{
    private readonly IRedisService _redisService;
    private readonly EventbusOptions _options;

    public RedisQueueProducer(IRedisService redisService, IOptions<EventbusOptions> options)
    {
        _redisService = redisService;
        _options = options.Value;
    }

    public async Task EnqueueAsync(string groupCode, string eventCode, string eventId, string eventData, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(groupCode))
        {
            throw new ArgumentException("分组编码不能为空", nameof(groupCode));
        }

        var message = new QueueMessage
        {
            Version = QueueMessage.NormalizeVersion(_options.MessageVersion),
            EventId = eventId,
            EventCode = eventCode,
            EventData = eventData,
        };
        var payload = JsonSerializer.Serialize(message);
        var db = _redisService.GetDatabase();
        await db.ListLeftPushAsync(GetQueueKey(groupCode), payload);
    }

    private string GetQueueKey(string groupCode)
    {
        return $"{_options.Prefix}:EventBus:Queue:{groupCode}";
    }
}
