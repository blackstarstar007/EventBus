namespace DotNetCore.EventBus.Infrastructure.Abstractions;

/// <summary>
/// 事件发布命令
/// </summary>
public class EventPublishCommand
{
    /// <summary>
    /// 发布事件应用ID
    /// </summary>
    public string ClientId { get; set; }

    /// <summary>
    /// 事件ID，为空时自动生成
    /// </summary>
    public string EventId { get; set; }

    /// <summary>
    /// 事件名称，为空时取注册事件名称
    /// </summary>
    public string EventName { get; set; }

    /// <summary>
    /// 业务标识（订单号、交易号等唯一特性字段）
    /// </summary>
    public string BizNo { get; set; }

    /// <summary>
    /// 事件消息业务JSON数据
    /// </summary>
    public string EventData { get; set; }

    /// <summary>
    /// 备注
    /// </summary>
    public string Remark { get; set; }

    /// <summary>
    /// 创建人ID
    /// </summary>
    public string CreatedBy { get; set; }

    /// <summary>
    /// 创建人名称
    /// </summary>
    public string CreatedName { get; set; }
}
