using DotNetCore.EventBus.Infrastructure.Models;

namespace DotNetCore.EventBus.Infrastructure.ViewModel;

/// <summary>
/// 分组运行日志视图模型
/// </summary>
public class EventbusGroupLogViewModel
{
    /// <summary>
    /// 分组信息
    /// </summary>
    public EventbusGroup Group { get; set; }

    /// <summary>
    /// 是否正在运行（落库状态）
    /// </summary>
    public bool IsRunning { get; set; }

    /// <summary>
    /// 运行日志
    /// </summary>
    public List<EventbusGroupLog> Logs { get; set; } = new();
}
