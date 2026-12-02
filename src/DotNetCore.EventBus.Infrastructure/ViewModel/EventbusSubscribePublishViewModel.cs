using DotNetCore.EventBus.Infrastructure.Dto;
using DotNetCore.EventBus.Infrastructure.Models;

namespace DotNetCore.EventBus.Infrastructure.ViewModel;

/// <summary>
/// 订阅事件-发布消息视图模型
/// </summary>
public class EventbusSubscribePublishViewModel
{
    /// <summary>
    /// 订阅信息
    /// </summary>
    public EventbusSubscribeList Subscribe { get; set; }

    /// <summary>
    /// 对应的事件注册信息
    /// </summary>
    public EventbusRegisterList Register { get; set; }

    /// <summary>
    /// 可选的发布应用
    /// </summary>
    public List<Applications> Applications { get; set; } = new();

    /// <summary>
    /// 发布请求
    /// </summary>
    public EventbusSubscribePublishRequest Request { get; set; }
}
