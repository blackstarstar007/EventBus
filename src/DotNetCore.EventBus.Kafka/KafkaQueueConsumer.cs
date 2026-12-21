using System.Collections.Concurrent;
using System.Text.Json;
using Confluent.Kafka;
using DotNetCore.EventBus.Infrastructure.Abstractions;
using DotNetCore.EventBus.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DotNetCore.EventBus.Kafka;

/// <summary>
/// Kafka 队列消费者：每个事件总线分组使用独立消费者组，订阅该分组下的注册事件 Topic。
/// 关闭自动提交，消息处理完成后由 <see cref="Commit"/> 提交 offset。
/// </summary>
public class KafkaQueueConsumer : IQueueConsumer, IDisposable
{
    private const string ServiceDesc = "【事件总线】";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private readonly ILogger<KafkaQueueConsumer> _logger;
    private readonly KafkaOptions _kafkaOptions;
    private readonly EventbusOptions _eventbusOptions;
    private readonly IKafkaTopicAdmin _topicAdmin;
    private readonly ConcurrentDictionary<string, GroupConsumerState> _consumers = new(StringComparer.Ordinal);
    private readonly object _consumersLock = new();

    /// <summary>
    /// 构造函数
    /// </summary>
    public KafkaQueueConsumer(
        ILogger<KafkaQueueConsumer> logger,
        IOptions<KafkaOptions> kafkaOptions,
        IOptions<EventbusOptions> eventbusOptions,
        IKafkaTopicAdmin topicAdmin)
    {
        _logger = logger;
        _kafkaOptions = kafkaOptions.Value;
        _eventbusOptions = eventbusOptions.Value;
        _topicAdmin = topicAdmin;
    }

    /// <summary>
    /// 拉取消息
    /// </summary>
    public async Task<List<ConsumerResult>> Consume(string groupCode, List<string> topics, CancellationToken ct = default)
    {
        var results = new List<ConsumerResult>();
        if (string.IsNullOrWhiteSpace(groupCode) || topics == null || topics.Count == 0)
        {
            return results;
        }

        var kafkaTopics = topics
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => KafkaTopicName.GetTopic(_kafkaOptions, _eventbusOptions, x))
            .Distinct(StringComparer.Ordinal)
            .OrderBy(x => x)
            .ToList();
        if (kafkaTopics.Count == 0)
        {
            return results;
        }

        if (_kafkaOptions.AutoCreateTopics)
        {
            foreach (var topic in kafkaTopics)
            {
                await _topicAdmin.EnsureTopicAsync(topic, ct);
            }
        }

        var state = GetOrCreateConsumer(groupCode);
        EnsureSubscription(state, kafkaTopics);

        var batchSize = _kafkaOptions.BatchSize > 0 ? _kafkaOptions.BatchSize : 50;
        var timeout = TimeSpan.FromMilliseconds(_kafkaOptions.ConsumeTimeoutMs > 0 ? _kafkaOptions.ConsumeTimeoutMs : 100);

        while (results.Count < batchSize && !ct.IsCancellationRequested)
        {
            ConsumeResult<Ignore, string>? consumeResult = null;
            try
            {
                consumeResult = state.Consumer.Consume(timeout);
            }
            catch (KafkaException ex)
            {
                _logger.LogError(ex, $"{ServiceDesc}，Kafka 消费异常，分组：{groupCode}");
                break;
            }

            if (consumeResult == null || consumeResult.IsPartitionEOF)
            {
                break;
            }

            state.TrackDelivered(consumeResult.TopicPartitionOffset);

            var result = Map(consumeResult);
            if (result == null)
            {
                // 无法解析的消息直接提交 offset，避免阻塞后续消息
                CommitOffset(state, consumeResult.TopicPartitionOffset, null);
                continue;
            }
            results.Add(result);
        }

        if (ct.IsCancellationRequested)
        {
            // 分组停止消费时主动退订，避免实例继续占用 Kafka 分区
            TryUnsubscribe(state);
        }

        return results;
    }

    /// <summary>
    /// 提交消息处理结果（提交 offset）
    /// </summary>
    public Task Commit(string groupCode, ConsumerResult result, CancellationToken ct = default)
    {
        if (result == null || string.IsNullOrWhiteSpace(result.ReceiptHandle))
        {
            return Task.CompletedTask;
        }
        if (!_consumers.TryGetValue(groupCode, out var state))
        {
            return Task.CompletedTask;
        }

        var topicPartitionOffset = ParseReceiptHandle(result.ReceiptHandle);
        if (topicPartitionOffset != null)
        {
            CommitOffset(state, topicPartitionOffset, result.EventId);
        }

        return Task.CompletedTask;
    }

    private ConsumerResult? Map(ConsumeResult<Ignore, string> consumeResult)
    {
        try
        {
            var message = JsonSerializer.Deserialize<QueueMessage>(consumeResult.Message.Value, JsonOptions);
            if (message != null && !string.IsNullOrEmpty(message.EventId))
            {
                if (!message.IsSupportedBy(_eventbusOptions.MessageVersion))
                {
                    _logger.LogWarning($"{ServiceDesc}，Kafka 消息版本不受支持，Version：{message.Version}，当前最高支持版本：{QueueMessage.NormalizeVersion(_eventbusOptions.MessageVersion)}，EventId：{message.EventId}");
                    return null;
                }

                return new ConsumerResult
                {
                    EventId = message.EventId,
                    Topic = message.EventCode,
                    Message = message.EventData,
                    ReceiptHandle = BuildReceiptHandle(consumeResult),
                };
            }
            _logger.LogWarning($"{ServiceDesc}，Kafka 消息格式不正确，Topic：{consumeResult.Topic}，Partition：{consumeResult.Partition.Value}，Offset：{consumeResult.Offset.Value}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"{ServiceDesc}，Kafka 消息反序列化失败，Topic：{consumeResult.Topic}");
        }
        return null;
    }

    private static string BuildReceiptHandle(ConsumeResult<Ignore, string> consumeResult)
    {
        return $"{consumeResult.Topic}|{consumeResult.Partition.Value}|{consumeResult.Offset.Value}";
    }

    private static TopicPartitionOffset? ParseReceiptHandle(string receiptHandle)
    {
        var parts = receiptHandle.Split('|');
        if (parts.Length != 3
            || string.IsNullOrWhiteSpace(parts[0])
            || !int.TryParse(parts[1], out var partition)
            || partition < 0
            || !long.TryParse(parts[2], out var offset)
            || offset < 0)
        {
            return null;
        }
        return new TopicPartitionOffset(parts[0], new Partition(partition), new Offset(offset + 1));
    }

    private GroupConsumerState GetOrCreateConsumer(string groupCode)
    {
        if (_consumers.TryGetValue(groupCode, out var state))
        {
            return state;
        }

        lock (_consumersLock)
        {
            if (!_consumers.TryGetValue(groupCode, out state))
            {
                state = CreateConsumer(groupCode);
                _consumers[groupCode] = state;
            }
            return state;
        }
    }

    private GroupConsumerState CreateConsumer(string groupCode)
    {
        var groupId = KafkaTopicName.GetGroupId(_kafkaOptions, _eventbusOptions, groupCode);
        var config = new ConsumerConfig
        {
            BootstrapServers = _kafkaOptions.BootstrapServers,
            GroupId = groupId,
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false,
            AllowAutoCreateTopics = _kafkaOptions.AutoCreateTopics,
        };
        KafkaClientConfigBuilder.ApplySecurity(config, _kafkaOptions);
        var consumer = new ConsumerBuilder<Ignore, string>(config)
            .SetErrorHandler((_, error) =>
            {
                _logger.LogError($"{ServiceDesc}，Kafka 消费客户端异常，GroupId：{groupId}，Code：{error.Code}，Reason：{error.Reason}");
            })
            .Build();
        return new GroupConsumerState(groupId, consumer);
    }

    private void EnsureSubscription(GroupConsumerState state, List<string> kafkaTopics)
    {
        var signature = string.Join(",", kafkaTopics);
        lock (state.Sync)
        {
            if (state.SubscriptionSignature == signature)
            {
                return;
            }

            try
            {
                state.Consumer.Subscribe(kafkaTopics);
                state.SubscriptionSignature = signature;
                _logger.LogInformation($"{ServiceDesc}，Kafka 订阅成功，GroupId：{state.GroupId}，Topics：{signature}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{ServiceDesc}，Kafka 订阅失败，GroupId：{state.GroupId}，Topics：{signature}");
            }
        }
    }

    private void CommitOffset(GroupConsumerState state, TopicPartitionOffset topicPartitionOffset, string? eventId)
    {
        if (!state.TryAcceptCommit(topicPartitionOffset))
        {
            _logger.LogWarning($"{ServiceDesc}，Kafka offset 非连续，跳过提交，GroupId：{state.GroupId}，Topic：{topicPartitionOffset.Topic}，Partition：{topicPartitionOffset.Partition.Value}，Offset：{topicPartitionOffset.Offset.Value}，EventId：{eventId}");
            return;
        }

        try
        {
            state.Consumer.Commit(new[] { topicPartitionOffset });
        }
        catch (KafkaException ex)
        {
            state.RollbackCommit(topicPartitionOffset);
            _logger.LogWarning(ex, $"{ServiceDesc}，Kafka 提交 offset 失败，GroupId：{state.GroupId}，EventId：{eventId}");
        }
        catch (Exception ex)
        {
            state.RollbackCommit(topicPartitionOffset);
            _logger.LogError(ex, $"{ServiceDesc}，Kafka 提交 offset 异常，GroupId：{state.GroupId}，EventId：{eventId}");
        }
    }

    private void TryUnsubscribe(GroupConsumerState state)
    {
        lock (state.Sync)
        {
            if (string.IsNullOrEmpty(state.SubscriptionSignature))
            {
                return;
            }

            try
            {
                state.Consumer.Unsubscribe();
                state.SubscriptionSignature = string.Empty;
                _logger.LogInformation($"{ServiceDesc}，Kafka 已退订，GroupId：{state.GroupId}");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, $"{ServiceDesc}，Kafka 退订失败，GroupId：{state.GroupId}");
            }
        }
    }

    /// <summary>
    /// 释放资源
    /// </summary>
    public void Dispose()
    {
        foreach (var state in _consumers.Values)
        {
            try
            {
                state.Consumer.Close();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, $"{ServiceDesc}，Kafka 消费者关闭失败，GroupId：{state.GroupId}");
            }
            state.Consumer.Dispose();
        }
        _consumers.Clear();
    }

    private sealed class GroupConsumerState
    {
        private readonly Dictionary<string, long> _lastCommittedOffsets = new(StringComparer.Ordinal);

        public GroupConsumerState(string groupId, IConsumer<Ignore, string> consumer)
        {
            GroupId = groupId;
            Consumer = consumer;
        }

        public string GroupId { get; }

        public IConsumer<Ignore, string> Consumer { get; }

        public string SubscriptionSignature { get; set; } = string.Empty;

        public object Sync { get; } = new();

        public void TrackDelivered(TopicPartitionOffset topicPartitionOffset)
        {
            lock (Sync)
            {
                var key = GetKey(topicPartitionOffset.TopicPartition);
                if (!_lastCommittedOffsets.ContainsKey(key))
                {
                    _lastCommittedOffsets[key] = topicPartitionOffset.Offset.Value - 1;
                }
            }
        }

        public bool TryAcceptCommit(TopicPartitionOffset topicPartitionOffset)
        {
            lock (Sync)
            {
                var key = GetKey(topicPartitionOffset.TopicPartition);
                if (!_lastCommittedOffsets.TryGetValue(key, out var lastCommittedOffset))
                {
                    return false;
                }
                if (topicPartitionOffset.Offset.Value != lastCommittedOffset + 1)
                {
                    return false;
                }
                _lastCommittedOffsets[key] = topicPartitionOffset.Offset.Value;
                return true;
            }
        }

        public void RollbackCommit(TopicPartitionOffset topicPartitionOffset)
        {
            lock (Sync)
            {
                var key = GetKey(topicPartitionOffset.TopicPartition);
                if (_lastCommittedOffsets.TryGetValue(key, out var lastCommittedOffset)
                    && lastCommittedOffset == topicPartitionOffset.Offset.Value)
                {
                    _lastCommittedOffsets[key] = topicPartitionOffset.Offset.Value - 1;
                }
            }
        }

        private static string GetKey(TopicPartition topicPartition)
        {
            return $"{topicPartition.Topic}|{topicPartition.Partition.Value}";
        }
    }
}
