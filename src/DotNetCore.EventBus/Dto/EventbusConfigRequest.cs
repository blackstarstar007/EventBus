#nullable disable
namespace DotNetCore.EventBus.Dto;

/// <summary>
/// 事件总线配置查询请求
/// </summary>
public class EventbusConfigRequest : BasePagingRequest
{
    /// <summary>
    /// Provider 类型
    /// </summary>
    public string Provider { get; set; }

    /// <summary>
    /// 前缀标识
    /// </summary>
    public string TopicPrefix { get; set; }
}
