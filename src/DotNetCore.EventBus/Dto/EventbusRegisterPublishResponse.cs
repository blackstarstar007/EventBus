#nullable disable
using DotNetCore.EventBus.Dto;
using DotNetCore.EventBus.Infrastructure.Models;

namespace DotNetCore.EventBus.Dto;

/// <summary>
/// 注册事件-发布消息视图模型
/// </summary>
public class EventbusRegisterPublishResponse
{
    /// <summary>
    /// 注册事件信息
    /// </summary>
    public EventbusRegisterList Register { get; set; }

    /// <summary>
    /// 可选的发布应用
    /// </summary>
    public List<Applications> Applications { get; set; } = new();

    /// <summary>
    /// 发布请求
    /// </summary>
    public EventbusRegisterPublishRequest Request { get; set; }
}
