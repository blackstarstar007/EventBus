using System.Text.RegularExpressions;
using DotNetCore.EventBus.Infrastructure.Options;

namespace DotNetCore.EventBus.Kafka;

/// <summary>
/// Kafka Topic / 消费者组命名规则
/// </summary>
internal static class KafkaTopicName
{
    private static readonly Regex InvalidChars = new("[^a-zA-Z0-9._-]", RegexOptions.Compiled);

    /// <summary>
    /// 获取事件对应的 Topic：{Prefix}_{EventCode}
    /// </summary>
    public static string GetTopic(KafkaOptions kafkaOptions, EventbusOptions eventbusOptions, string eventCode)
    {
        var prefix = GetPrefix(kafkaOptions, eventbusOptions);
        return Sanitize($"{prefix}_{eventCode}");
    }

    /// <summary>
    /// 获取事件总线分组对应的 Kafka 消费者组：{Prefix}-{GroupId}-{GroupCode}
    /// </summary>
    public static string GetGroupId(KafkaOptions kafkaOptions, EventbusOptions eventbusOptions, string groupCode)
    {
        var prefix = GetPrefix(kafkaOptions, eventbusOptions);
        var baseGroupId = string.IsNullOrWhiteSpace(kafkaOptions.GroupId) ? "eventbus" : kafkaOptions.GroupId.Trim();
        return Sanitize($"{prefix}-{baseGroupId}-{groupCode}");
    }

    private static string GetPrefix(KafkaOptions kafkaOptions, EventbusOptions eventbusOptions)
    {
        if (!string.IsNullOrWhiteSpace(kafkaOptions.TopicPrefix))
        {
            return kafkaOptions.TopicPrefix.Trim();
        }
        if (!string.IsNullOrWhiteSpace(eventbusOptions.Prefix))
        {
            return eventbusOptions.Prefix.Trim();
        }
        return "eventbus";
    }

    private static string Sanitize(string value)
    {
        var result = InvalidChars.Replace(value ?? string.Empty, "_");
        if (string.IsNullOrWhiteSpace(result) || result == "." || result == "..")
        {
            result = "eventbus";
        }
        return result.Length > 200 ? result.Substring(0, 200) : result;
    }
}
