using DotNetCore.EventBus.Dto;
using DotNetCore.EventBus.Infrastructure.Models;
using DotNetCore.EventBus.Infrastructure.Results;

namespace DotNetCore.EventBus.IServices;

/// <summary>
/// 注册事件服务
/// </summary>
public interface IEventRegisterService
{
    /// <summary>
    /// 分页查询注册事件列表
    /// </summary>
    Task<PaginationResponse<QueryEventbusRegisterListResponse>> GetPageAsync(GetEventbusRegisterListRequest request);

    /// <summary>
    /// 查询全部事件分组（用于表单下拉）
    /// </summary>
    Task<List<EventbusGroup>> GetGroupsAsync();

    /// <summary>
    /// 按主键查询注册事件，不存在返回 null
    /// </summary>
    Task<EventbusRegisterList?> GetByIdAsync(string id);

    /// <summary>
    /// 获取发布消息页面数据，注册事件不存在返回 null
    /// </summary>
    Task<EventbusRegisterPublishResponse?> GetPublishViewModelAsync(string id);

    /// <summary>
    /// 查询可选的发布应用列表
    /// </summary>
    Task<List<Applications>> GetApplicationsAsync();

    /// <summary>
    /// 发布单条事件消息
    /// </summary>
    Task PublishAsync(EventbusRegisterList register, EventbusRegisterPublishRequest request, CancellationToken ct = default);

    /// <summary>
    /// 模拟批量发布事件消息
    /// </summary>
    Task<ResultMessage<EventbusRegisterSimulatePublishResponse>> SimulatePublishAsync(EventbusRegisterSimulatePublishRequest request, CancellationToken ct = default);

    /// <summary>
    /// 计算注册事件参数签名并返回拼接过程
    /// </summary>
    Task<EventbusRegisterSignResponse> GetSignAsync(string id, string parameters, string secret);

    /// <summary>
    /// 根据发布应用密钥计算消息签名
    /// </summary>
    Task<string> GetPublishSignAsync(string clientId, string eventData);

    /// <summary>
    /// 新增注册事件
    /// </summary>
    Task CreateAsync(EventbusRegisterListCreateRequest request, CancellationToken ct = default);

    /// <summary>
    /// 编辑注册事件
    /// </summary>
    Task UpdateAsync(EventbusRegisterList model, EventbusRegisterListEditRequest request, CancellationToken ct = default);

    /// <summary>
    /// 删除注册事件
    /// </summary>
    Task DeleteAsync(string id, CancellationToken ct = default);
}
