#nullable disable
namespace DotNetCore.EventBus.Dto;

/// <summary>
/// 新增事件总线配置请求
/// </summary>
public class EventbusConfigCreateRequest
{
    /// <summary>
    /// Provider 类型
    /// </summary>
    public string Provider { get; set; } = "Default";

    /// <summary>
    /// 前缀标识
    /// </summary>
    public string TopicPrefix { get; set; } = "dotnet_eventbus";

    /// <summary>
    /// 重试次数
    /// </summary>
    public int RetryCount { get; set; } = 3;

    /// <summary>
    /// 重试间隔，如：5,10,30
    /// </summary>
    public string RetryInterval { get; set; } = "5,10,30";

    /// <summary>
    /// Redis 配置 JSON
    /// </summary>
    public string RedisConfigJson { get; set; }

    /// <summary>
    /// 备注
    /// </summary>
    public string Remark { get; set; }
}
