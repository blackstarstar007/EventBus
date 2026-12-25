#nullable disable
namespace DotNetCore.EventBus.Dto;

/// <summary>
/// 消费执行耗时最长的记录（按事件编码分组统计）
/// </summary>
public class TopSlowExecutionResponse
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
    /// 最大执行耗时（毫秒）
    /// </summary>
    public long? MaxElapsedMs { get; set; }

    /// <summary>
    /// 平均执行耗时（毫秒）
    /// </summary>
    public double AvgElapsedMs { get; set; }

    /// <summary>
    /// 执行次数
    /// </summary>
    public int RecordCount { get; set; }
}
