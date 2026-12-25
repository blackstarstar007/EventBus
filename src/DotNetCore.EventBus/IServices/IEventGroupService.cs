using DotNetCore.EventBus.Dto;
using DotNetCore.EventBus.Infrastructure.Models;

namespace DotNetCore.EventBus.IServices;

/// <summary>
/// 事件分组服务
/// </summary>
public interface IEventGroupService
{
    /// <summary>
    /// 分页查询事件分组列表
    /// </summary>
    Task<PaginationResponse<EventbusGroupResponse>> GetPageAsync(EventbusGroupRequest request);

    /// <summary>
    /// 启动分组消费
    /// </summary>
    Task<string> StartAsync(string id, CancellationToken ct = default);

    /// <summary>
    /// 停止分组消费
    /// </summary>
    Task<string> StopAsync(string id, CancellationToken ct = default);

    /// <summary>
    /// 获取分组运行日志视图模型，分组不存在时返回 null
    /// </summary>
    Task<EventbusGroupLogResponse?> GetLogsViewModelAsync(string id);

    /// <summary>
    /// 获取分组运行状态与运行日志（轮询使用）
    /// </summary>
    Task<(bool IsRunning, IReadOnlyList<EventbusGroupLog> Logs)> GetLogsAsync(string groupCode, int take = 200);

    /// <summary>
    /// 新增事件分组
    /// </summary>
    Task CreateAsync(EventbusGroupCreateRequest request, CancellationToken ct = default);

    /// <summary>
    /// 获取可编辑的事件分组，不存在返回 null，内置分组禁止编辑
    /// </summary>
    Task<EventbusGroup?> GetEditableAsync(string id);

    /// <summary>
    /// 编辑事件分组
    /// </summary>
    Task UpdateAsync(EventbusGroup model, EventbusGroupEditRequest request, CancellationToken ct = default);

    /// <summary>
    /// 获取事件分组详情，不存在返回 null
    /// </summary>
    Task<EventbusGroup?> GetByIdAsync(string id);

    /// <summary>
    /// 删除事件分组
    /// </summary>
    Task DeleteAsync(string id, CancellationToken ct = default);
}
