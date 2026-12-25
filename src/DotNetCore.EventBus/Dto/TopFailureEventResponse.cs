#nullable disable
namespace DotNetCore.EventBus.Dto;

/// <summary>
/// 失败最多的事件统计
/// </summary>
public class TopFailureEventResponse
{
    /// <summary>
    /// 事件编码
    /// </summary>
    public string EventCode { get; set; }

    /// <summary>
    /// 事件名称
    /// </summary>
    public string EventName { get; set; }

    /// <summary>
    /// 失败次数
    /// </summary>
    public int FailCount { get; set; }
}
