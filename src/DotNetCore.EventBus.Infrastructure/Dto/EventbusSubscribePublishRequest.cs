namespace DotNetCore.EventBus.Infrastructure.Dto;

/// <summary>
/// 订阅事件-发布消息请求
/// </summary>
public class EventbusSubscribePublishRequest
{
    /// <summary>
    /// 订阅事件id
    /// </summary>
    public string SubscribeId { get; set; }

    /// <summary>
    /// 发布应用ID
    /// </summary>
    public string ClientId { get; set; }

    /// <summary>
    /// 事件id，用于幂等处理，为空时自动生成
    /// </summary>
    public string EventId { get; set; }

    /// <summary>
    /// 事件消息业务json数据，默认取注册事件的事件参数
    /// </summary>
    public string EventData { get; set; }

    /// <summary>
    /// 备注
    /// </summary>
    public string Remark { get; set; }
}
