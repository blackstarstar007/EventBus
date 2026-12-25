#nullable disable
namespace DotNetCore.EventBus.Dto;

/// <summary>
/// 注册事件-模拟发布单条消息明细
/// </summary>
public class EventbusRegisterSimulatePublishItemResponse
{
    /// <summary>
    /// 序号（从 1 开始）
    /// </summary>
    public int Index { get; set; }

    /// <summary>
    /// 事件ID
    /// </summary>
    public string EventId { get; set; }

    /// <summary>
    /// 业务编号
    /// </summary>
    public string BizNo { get; set; }

    /// <summary>
    /// 事件消息业务json数据
    /// </summary>
    public string EventData { get; set; }

    /// <summary>
    /// 是否发布成功
    /// </summary>
    public bool IsSuccess { get; set; }

    /// <summary>
    /// 失败原因
    /// </summary>
    public string ErrorMessage { get; set; }
}
