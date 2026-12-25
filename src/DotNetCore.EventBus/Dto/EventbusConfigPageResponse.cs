#nullable disable
using DotNetCore.EventBus.Dto;

namespace DotNetCore.EventBus.Dto;

/// <summary>
/// 事件总线配置列表视图模型
/// </summary>
public class EventbusConfigPageResponse
{
    public PaginationResponse<EventbusConfigResponse> Page { get; set; }

    /// <summary>
    /// Provider 下拉框选项
    /// </summary>
    public IReadOnlyList<string> Providers { get; set; } = new List<string>();
}
