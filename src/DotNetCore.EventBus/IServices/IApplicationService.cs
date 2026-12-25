using DotNetCore.EventBus.Dto;
using DotNetCore.EventBus.Infrastructure.Models;

namespace DotNetCore.EventBus.IServices;

/// <summary>
/// 应用管理服务
/// </summary>
public interface IApplicationService
{
    /// <summary>
    /// 分页查询应用列表
    /// </summary>
    Task<PaginationResponse<ApplicationResponse>> GetPageAsync(ApplicationRequest request);

    /// <summary>
    /// 新增应用
    /// </summary>
    Task CreateAsync(ApplicationCreateRequest request, CancellationToken ct = default);

    /// <summary>
    /// 获取应用编辑信息，不存在时返回 null
    /// </summary>
    Task<ApplicationEditRequest?> GetEditAsync(long id);

    /// <summary>
    /// 编辑应用，记录不存在时返回 false
    /// </summary>
    Task<bool> EditAsync(ApplicationEditRequest request, CancellationToken ct = default);

    /// <summary>
    /// 获取应用详情，不存在时返回 null
    /// </summary>
    Task<Applications?> GetDetailAsync(long id);

    /// <summary>
    /// 删除应用，记录不存在时返回 false
    /// </summary>
    Task<bool> DeleteAsync(long id, CancellationToken ct = default);
}
