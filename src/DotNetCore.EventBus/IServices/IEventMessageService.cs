using DotNetCore.EventBus.Dto;

namespace DotNetCore.EventBus.IServices;

/// <summary>
/// 事件消息服务
/// </summary>
public interface IEventMessageService
{
    /// <summary>
    /// 分页查询发布消息列表
    /// </summary>
    Task<PaginationResponse<EventbusPublishMessageRecordResponse>> GetPageAsync(GetEventbusPublishMessageRecordRequest request);

    /// <summary>
    /// 查询消息事件数据
    /// </summary>
    Task<(bool Found, string? EventData)> GetEventDataAsync(string id);

    /// <summary>
    /// 获取消息详情及订阅执行记录分页
    /// </summary>
    Task<EventMessageDetailResponse?> GetDetailAsync(string id, int pageIndex = 1);

    /// <summary>
    /// 分页查询订阅应用执行记录
    /// </summary>
    Task<PaginationResponse<EventbusSubscribeMessageRecordResponse>> GetSubscribeRecordsAsync(GetEventbusSubscribeMessageRecordRequest request);

    /// <summary>
    /// 查询订阅应用执行记录详情
    /// </summary>
    Task<EventbusSubscribeMessageRecordResponse?> GetSubscribeRecordDetailAsync(string id);

    /// <summary>
    /// 重试发布单条消息，消息不存在返回 false
    /// </summary>
    Task<bool> RetryAsync(string id, CancellationToken ct = default);

    /// <summary>
    /// 批量重试发布消息
    /// </summary>
    Task<(int SuccessCount, int TotalCount)> BatchRetryAsync(List<string> ids, CancellationToken ct = default);
}
