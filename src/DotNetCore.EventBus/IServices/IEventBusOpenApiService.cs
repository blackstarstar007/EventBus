using DotNetCore.EventBus.Dto;

namespace DotNetCore.EventBus.IServices;

/// <summary>
/// 事件总线对外接口服务
/// </summary>
public interface IEventBusOpenApiService
{
    /// <summary>
    /// 发布事件消息
    /// </summary>
    Task PublishAsync(EventBusPublishRequest request, CancellationToken ct = default);
}
