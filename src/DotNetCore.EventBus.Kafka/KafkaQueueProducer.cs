using System.Text.Encodings.Web;
using System.Text.Json;
using Confluent.Kafka;
using DotNetCore.EventBus.Infrastructure.Abstractions;
using DotNetCore.EventBus.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DotNetCore.EventBus.Kafka;

/// <summary>
/// Kafka 队列生产者：消息落库后写入 Kafka Topic
/// </summary>
public class KafkaQueueProducer : IQueueProducer, IDisposable
{
    private const string ServiceDesc = "【事件总线】";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        // 允许中文、特殊符号等不被转义
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly ILogger<KafkaQueueProducer> _logger;
    private readonly KafkaOptions _kafkaOptions;
    private readonly EventbusOptions _eventbusOptions;
    private readonly IKafkaTopicAdmin _topicAdmin;
    private readonly Lazy<IProducer<Null, string>> _producer;

    /// <summary>
    /// 构造函数
    /// </summary>
    public KafkaQueueProducer(
        ILogger<KafkaQueueProducer> logger,
        IOptions<KafkaOptions> kafkaOptions,
        IOptions<EventbusOptions> eventbusOptions,
        IKafkaTopicAdmin topicAdmin)
    {
        _logger = logger;
        _kafkaOptions = kafkaOptions.Value;
        _eventbusOptions = eventbusOptions.Value;
        _topicAdmin = topicAdmin;
        _producer = new Lazy<IProducer<Null, string>>(BuildProducer, LazyThreadSafetyMode.ExecutionAndPublication);
    }

    /// <summary>
    /// 将消息写入 Kafka
    /// </summary>
    public async Task EnqueueAsync(string groupCode, string eventCode, string eventId, string eventData, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(groupCode))
        {
            throw new ArgumentException("分组编码不能为空", nameof(groupCode));
        }
        if (string.IsNullOrWhiteSpace(eventCode))
        {
            throw new ArgumentException("事件编码不能为空", nameof(eventCode));
        }

        var topic = KafkaTopicName.GetTopic(_kafkaOptions, _eventbusOptions, eventCode);
        if (_kafkaOptions.AutoCreateTopics)
        {
            await _topicAdmin.EnsureTopicAsync(topic, ct);
        }

        var message = new QueueMessage
        {
            Version = QueueMessage.NormalizeVersion(_eventbusOptions.MessageVersion),
            EventId = eventId,
            EventCode = eventCode,
            EventData = eventData,
        };
        var payload = JsonSerializer.Serialize(message, JsonOptions);

        try
        {
            var delivery = await _producer.Value.ProduceAsync(
                topic,
                new Message<Null, string> { Value = payload },
                ct);
            _logger.LogDebug($"{ServiceDesc}，Kafka 消息发送成功，EventId：{eventId}，Topic：{delivery.TopicPartitionOffset}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"{ServiceDesc}，Kafka 消息发送失败，EventId：{eventId}，EventCode：{eventCode}");
            throw;
        }
    }

    private IProducer<Null, string> BuildProducer()
    {
        var config = new ProducerConfig
        {
            BootstrapServers = _kafkaOptions.BootstrapServers,
            AllowAutoCreateTopics = _kafkaOptions.AutoCreateTopics,
            QueueBufferingMaxMessages = 10000,
            MessageTimeoutMs = 5000,
            RequestTimeoutMs = 3000,
        };
        KafkaClientConfigBuilder.ApplySecurity(config, _kafkaOptions);
        return new ProducerBuilder<Null, string>(config).Build();
    }

    /// <summary>
    /// 释放资源
    /// </summary>
    public void Dispose()
    {
        if (!_producer.IsValueCreated)
        {
            return;
        }

        try
        {
            _producer.Value.Flush(TimeSpan.FromSeconds(5));
        }
        catch
        {
            // 关闭阶段忽略刷新异常
        }
        _producer.Value.Dispose();
    }
}
