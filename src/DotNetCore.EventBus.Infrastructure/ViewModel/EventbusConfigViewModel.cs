using DotNetCore.EventBus.Infrastructure.Dto;

namespace DotNetCore.EventBus.Infrastructure.ViewModel;

/// <summary>
/// 事件总线配置列表视图模型
/// </summary>
public class EventbusConfigViewModel
{
    public PaginationViewModel<EventbusConfigResponse> Page { get; set; }

    /// <summary>
    /// Provider 下拉框选项
    /// </summary>
    public IReadOnlyList<string> Providers { get; set; } = new List<string>();
}
