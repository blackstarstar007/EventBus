namespace DotNetCore.EventBus.Infrastructure.Dto;

/// <summary>
/// 消费执行耗时最长的记录
/// </summary>
public class TopSlowExecutionResponse
{
    /// <summary>
    /// 事件消息id
    /// </summary>
    public string EventId { get; set; }

    /// <summary>
    /// 事件编码
    /// </summary>
    public string EventCode { get; set; }

    /// <summary>
    /// 事件名称
    /// </summary>
    public string EventName { get; set; }

    /// <summary>
    /// 订阅应用id
    /// </summary>
    public string SubscribeClientId { get; set; }

    /// <summary>
    /// 执行耗时（毫秒）
    /// </summary>
    public long? ElapsedMs { get; set; }

    /// <summary>
    /// 响应状态码
    /// </summary>
    public int? ResponseStatus { get; set; }

    /// <summary>
    /// 执行状态
    /// </summary>
    public int? Status { get; set; }

    /// <summary>
    /// 执行时间
    /// </summary>
    public DateTime? CreatedTime { get; set; }
}
