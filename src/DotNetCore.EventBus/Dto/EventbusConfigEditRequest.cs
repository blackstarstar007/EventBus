#nullable disable
namespace DotNetCore.EventBus.Dto;

/// <summary>
/// 编辑事件总线配置请求
/// </summary>
public class EventbusConfigEditRequest
{
    public int Id { get; set; }

    /// <summary>
    /// Provider 类型
    /// </summary>
    public string Provider { get; set; }

    /// <summary>
    /// 前缀标识
    /// </summary>
    public string TopicPrefix { get; set; }

    /// <summary>
    /// 重试次数
    /// </summary>
    public int RetryCount { get; set; }

    /// <summary>
    /// 重试间隔，如：5,10,30
    /// </summary>
    public string RetryInterval { get; set; }

    /// <summary>
    /// Redis 配置 JSON
    /// </summary>
    public string RedisConfigJson { get; set; }

    /// <summary>
    /// 备注
    /// </summary>
    public string Remark { get; set; }
}
