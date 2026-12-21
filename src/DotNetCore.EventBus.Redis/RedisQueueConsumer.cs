using System.Text.Json;
using DotNetCore.EventBus.Infrastructure.Abstractions;
using DotNetCore.EventBus.Infrastructure.Options;
using DotNetCore.EventBus.Infrastructure.Redis;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace DotNetCore.EventBus.Redis;

/// <summary>
/// Redis 队列消费者：使用 List + 处理中列表实现“领取-确认”。
/// 生产端 LPUSH，消费端 RPOPLPUSH 到处理中列表，处理完成后 LREM 确认。
/// </summary>
public class RedisQueueConsumer : IQueueConsumer
{
    private const int BatchSize = 50;

    private readonly IRedisService _redisService;
    private readonly EventbusOptions _options;
    private readonly ILogger<RedisQueueConsumer> _logger;
    private readonly string _instanceId = $"{Environment.MachineName}:{Environment.ProcessId}:{Guid.NewGuid():N}";

    public RedisQueueConsumer(
        IRedisService redisService,
        IOptions<EventbusOptions> options,
        ILogger<RedisQueueConsumer> logger)
    {
        _redisService = redisService;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<List<ConsumerResult>> Consume(string groupCode, List<string> topics, CancellationToken ct = default)
    {
        var results = new List<ConsumerResult>();
        if (string.IsNullOrWhiteSpace(groupCode) || topics == null || topics.Count == 0)
        {
            return results;
        }

        var db = _redisService.GetDatabase();
        var queueKey = GetQueueKey(groupCode);
        var processingKey = GetProcessingKey(groupCode);

        // 非阻塞领取首条消息，空队列由上层循环延迟重试
        var payload = await db.ListRightPopLeftPushAsync(queueKey, processingKey);
        if (!payload.HasValue)
        {
            return results;
        }
        AddResult(results, payload, processingKey);

        // 其余消息非阻塞批量领取
        while (results.Count < BatchSize && !ct.IsCancellationRequested)
        {
            var next = await db.ListRightPopLeftPushAsync(queueKey, processingKey);
            if (!next.HasValue)
            {
                break;
            }
            AddResult(results, next, processingKey);
        }

        return results;
    }

    public async Task Commit(string groupCode, ConsumerResult result, CancellationToken ct = default)
    {
        if (result == null || string.IsNullOrEmpty(result.ReceiptHandle))
        {
            return;
        }
        var db = _redisService.GetDatabase();
        await db.ListRemoveAsync(GetProcessingKey(groupCode), result.ReceiptHandle, 1);
    }

    private void AddResult(List<ConsumerResult> results, RedisValue payload, string processingKey)
    {
        try
        {
            var message = JsonSerializer.Deserialize<QueueMessage>(payload.ToString());
            if (message != null && !string.IsNullOrEmpty(message.EventId))
            {
                if (!message.IsSupportedBy(_options.MessageVersion))
                {
                    _logger.LogWarning("Redis 队列消息版本不受支持，Version：{Version}，当前最高支持版本：{MaxVersion}，EventId：{EventId}",
                        message.Version, QueueMessage.NormalizeVersion(_options.MessageVersion), message.EventId);
                }
                else
                {
                    results.Add(new ConsumerResult
                    {
                        EventId = message.EventId,
                        Topic = message.EventCode,
                        Message = message.EventData,
                        ReceiptHandle = payload.ToString(),
                    });
                    return;
                }
            }
            else
            {
                _logger.LogWarning("Redis 队列消息格式不正确，payload：{Payload}", payload.ToString());
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Redis 队列消息反序列化失败，payload：{Payload}", payload.ToString());
        }

        // 无法识别的坏消息直接移出处理中列表，避免阻塞
        _ = _redisService.GetDatabase().ListRemoveAsync(processingKey, payload, 1);
    }

    private string GetQueueKey(string groupCode)
    {
        return $"{_options.Prefix}:EventBus:Queue:{groupCode}";
    }

    private string GetProcessingKey(string groupCode)
    {
        return $"{_options.Prefix}:EventBus:Processing:{groupCode}:{_instanceId}";
    }
}
