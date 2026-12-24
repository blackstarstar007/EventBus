using System.Runtime.CompilerServices;

namespace DotNetCore.EventBus.Infrastructure.Abstractions;

/// <summary>
/// 队列消息体（各队列实现统一使用，发布端写入，消费端反序列化）
/// </summary>
public class QueueMessage
{
    /// <summary>
    /// 消息体版本号；缺省视为默认版本，便于兼容旧消息
    /// </summary>
    public string Version { get; set; } 

    /// <summary>
    /// 事件ID
    /// </summary>
    public string EventId { get; set; } = string.Empty;

    /// <summary>
    /// 事件编码
    /// </summary>
    public string EventCode { get; set; } = string.Empty;

    /// <summary>
    /// 事件消息业务JSON数据
    /// </summary>
    public string EventData { get; set; } = string.Empty;

    /// <summary>
    /// 判断当前消息版本是否被指定最高版本支持
    /// </summary>
    public bool IsSupportedBy(string version)
    {
        return Version == version;
    }
}