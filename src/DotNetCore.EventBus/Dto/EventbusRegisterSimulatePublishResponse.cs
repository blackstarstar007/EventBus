#nullable disable
namespace DotNetCore.EventBus.Dto;

/// <summary>
/// 注册事件-模拟发布消息结果
/// </summary>
public class EventbusRegisterSimulatePublishResponse
{
    /// <summary>
    /// 成功数量
    /// </summary>
    public int SuccessCount { get; set; }

    /// <summary>
    /// 失败数量
    /// </summary>
    public int FailCount { get; set; }

    /// <summary>
    /// 每条模拟发布消息的明细
    /// </summary>
    public List<EventbusRegisterSimulatePublishItemResponse> Items { get; set; } = new();
}
