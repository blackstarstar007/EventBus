#nullable disable
namespace DotNetCore.EventBus.Dto;

/// <summary>
/// 执行次数最多的事件统计
/// </summary>
public class TopExecutionEventResponse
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
    /// 执行次数
    /// </summary>
    public int ExecuteCount { get; set; }
}
