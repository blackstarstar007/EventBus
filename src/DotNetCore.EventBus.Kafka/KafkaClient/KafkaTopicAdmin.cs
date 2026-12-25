using System.Collections.Concurrent;
using Confluent.Kafka;
using Confluent.Kafka.Admin;
using DotNetCore.EventBus.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DotNetCore.EventBus.Kafka;

/// <summary>
/// Kafka Topic 管理：按需创建 Topic，避免 Broker 关闭自动建 Topic 时生产/消费失败
/// </summary>
public interface IKafkaTopicAdmin
{
    /// <summary>
    /// 确保 Topic 存在
    /// </summary>
    /// <param name="topic">Topic 名称</param>
    /// <param name="ct">取消令牌</param>
    Task EnsureTopicAsync(string topic, CancellationToken ct = default);
}

/// <summary>
/// Kafka Topic 管理实现
/// </summary>
public sealed class KafkaTopicAdmin : IKafkaTopicAdmin, IDisposable
{
    private const string ServiceDesc = "【事件总线】";

    private readonly ILogger<KafkaTopicAdmin> _logger;
    private readonly KafkaOptions _options;
    private readonly ConcurrentDictionary<string, byte> _ensuredTopics = new(StringComparer.Ordinal);
    private readonly object _clientLock = new();
    private IAdminClient? _adminClient;

    /// <summary>
    /// 构造函数
    /// </summary>
    public KafkaTopicAdmin(ILogger<KafkaTopicAdmin> logger, IOptions<KafkaOptions> options)
    {
        _logger = logger;
        _options = options.Value;
    }

    /// <summary>
    /// 确保 Topic 存在（已创建过的 Topic 会缓存，避免重复请求 Broker）
    /// </summary>
    public async Task EnsureTopicAsync(string topic, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(topic) || _ensuredTopics.ContainsKey(topic))
        {
            return;
        }

        try
        {
            var adminClient = GetAdminClient();
            await adminClient.CreateTopicsAsync(new[]
            {
                new TopicSpecification
                {
                    Name = topic,
                    NumPartitions = _options.NumPartitions > 0 ? _options.NumPartitions : 1,
                    ReplicationFactor = _options.ReplicationFactor > 0 ? _options.ReplicationFactor : (short)1,
                }
            });

            _ensuredTopics[topic] = 1;
            _logger.LogInformation($"{ServiceDesc}，Kafka Topic 创建成功：{topic}");
        }
        catch (CreateTopicsException ex) when (ex.Results != null && ex.Results.Count > 0 && ex.Results.All(x => x.Error.Code == ErrorCode.TopicAlreadyExists))
        {
            _ensuredTopics[topic] = 1;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, $"{ServiceDesc}，Kafka Topic 检查/创建失败：{topic}");
        }
    }

    private IAdminClient GetAdminClient()
    {
        if (_adminClient != null)
        {
            return _adminClient;
        }

        lock (_clientLock)
        {
            if (_adminClient == null)
            {
                var config = new AdminClientConfig
                {
                    BootstrapServers = _options.BootstrapServers,
                };
                KafkaClientConfigBuilder.ApplySecurity(config, _options);
                _adminClient = new AdminClientBuilder(config).Build();
            }
            return _adminClient;
        }
    }

    /// <summary>
    /// 释放资源
    /// </summary>
    public void Dispose()
    {
        _adminClient?.Dispose();
    }
}
