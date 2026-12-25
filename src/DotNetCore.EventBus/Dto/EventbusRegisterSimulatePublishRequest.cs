#nullable disable
namespace DotNetCore.EventBus.Dto;

/// <summary>
/// 注册事件-模拟发布消息请求
/// </summary>
public class EventbusRegisterSimulatePublishRequest
{
    /// <summary>
    /// 注册事件id
    /// </summary>
    public string RegisterId { get; set; }

    /// <summary>
    /// 发布应用ID
    /// </summary>
    public string ClientId { get; set; }

    /// <summary>
    /// 模拟发布消息数量，默认 100，最大 1000
    /// </summary>
    public int Count { get; set; } = 100;

    /// <summary>
    /// 事件消息业务json数据，为空时取注册事件的事件参数
    /// </summary>
    public string EventData { get; set; }

    /// <summary>
    /// 备注
    /// </summary>
    public string Remark { get; set; }
}
