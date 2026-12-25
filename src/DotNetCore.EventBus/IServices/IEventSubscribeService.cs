using DotNetCore.EventBus.Dto;
using DotNetCore.EventBus.Infrastructure.Models;

namespace DotNetCore.EventBus.IServices;

/// <summary>
/// 事件订阅服务
/// </summary>
public interface IEventSubscribeService
{
    /// <summary>
    /// 分页查询订阅事件列表
    /// </summary>
    Task<PaginationResponse<QueryEventbusSubscribeListResponse>> GetPageAsync(GetSubscribeListRequest request);

    /// <summary>
    /// 查询全部事件分组（用于表单下拉）
    /// </summary>
    Task<List<EventbusGroup>> GetGroupsAsync();

    /// <summary>
    /// 查询全部应用（用于表单下拉）
    /// </summary>
    Task<List<Applications>> GetApplicationsAsync();

    /// <summary>
    /// 按分组查询可订阅的注册事件
    /// </summary>
    Task<List<QueryEventbusRegisterListResponse>> GetRegisterEventsAsync(string groupCode);

    /// <summary>
    /// 新增订阅事件
    /// </summary>
    Task CreateAsync(EventbusSubscribeListCreateRequest request, CancellationToken ct = default);

    /// <summary>
    /// 按主键查询订阅事件，不存在返回 null
    /// </summary>
    Task<EventbusSubscribeList?> GetByIdAsync(string id);

    /// <summary>
    /// 按事件编码与名称查询注册事件
    /// </summary>
    Task<EventbusRegisterList?> GetRegisterByEventAsync(string eventCode, string eventName);

    /// <summary>
    /// 编辑订阅事件
    /// </summary>
    Task UpdateAsync(EventbusSubscribeList model, EventbusSubscribeListEditRequest request, CancellationToken ct = default);

    /// <summary>
    /// 删除订阅事件，记录不存在返回 false
    /// </summary>
    Task<bool> DeleteAsync(string id, CancellationToken ct = default);
}
