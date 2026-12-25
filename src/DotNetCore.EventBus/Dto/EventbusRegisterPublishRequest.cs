#nullable disable
namespace DotNetCore.EventBus.Dto;

/// <summary>
/// 注册事件-发布消息请求
/// </summary>
public class EventbusRegisterPublishRequest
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
    /// 事件id，用于幂等处理，为空时自动生成
    /// </summary>
    public string EventId { get; set; }

    /// <summary>
    /// 业务标识（订单号、交易号等唯一特性字段）
    /// </summary>
    public string BizNo { get; set; }

    /// <summary>
    /// 事件消息业务json数据，默认取注册事件的事件参数
    /// </summary>
    public string EventData { get; set; }

    /// <summary>
    /// 备注
    /// </summary>
    public string Remark { get; set; }
}
