using DotNetCore.EventBus.Dto;

namespace DotNetCore.EventBus.IServices;

/// <summary>
/// 总览首页服务
/// </summary>
public interface IHomeService
{
    /// <summary>
    /// 获取总览统计数据
    /// </summary>
    Task<EventbusOverviewResponse> GetOverviewAsync();
}
