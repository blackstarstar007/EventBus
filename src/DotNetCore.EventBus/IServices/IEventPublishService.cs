using DotNetCore.EventBus.Infrastructure.Abstractions;
using DotNetCore.EventBus.Infrastructure.Models;

namespace DotNetCore.EventBus.IServices;

/// <summary>
/// 事件发布服务：负责注册事件查询、发布记录落库及入队
/// </summary>
public interface IEventPublishService
{
    /// <summary>
    /// 按事件编码查询注册事件
    /// </summary>
    Task<EventbusRegisterList> GetRegisterByEventCodeAsync(string eventCode);

    /// <summary>
    /// 按注册事件ID查询注册事件
    /// </summary>
    Task<EventbusRegisterList> GetRegisterByIdAsync(string id);

    /// <summary>
    /// 校验发布消息签名：MD5(事件数据参数按key排序拼接 key=value&amp;... + 应用密钥)
    /// </summary>
    void ValidatePublishSign(string eventData, string sign, string secret);

    /// <summary>
    /// 发布事件消息：校验事件ID唯一性、写入发布记录并投递到队列
    /// </summary>
    Task<EventbusPublishMessageRecord> PublishAsync(EventbusRegisterList register, EventPublishCommand command, CancellationToken ct = default);
}
