using DotNetCore.EventBus.Infrastructure.Abstractions;
using DotNetCore.EventBus.IServices;
using DotNetCore.EventBus.Dto;
using DotNetCore.EventBus.Infrastructure.Filter;
using DotNetCore.EventBus.Infrastructure.Models;
using DotNetCore.EventBus.Infrastructure.Models.Enums;
using Microsoft.Extensions.Logging;
using SqlSugar;

namespace DotNetCore.EventBus.Services;

/// <summary>
/// 事件消息服务
/// </summary>
public class EventMessageService : IEventMessageService
{
    private const string ServiceDesc = "【事件消息】";

    private readonly ISqlSugarClient _db;
    private readonly IQueueProducer _queueProducer;
    private readonly ILogger<EventMessageService> _logger;

    /// <summary>
    /// 构造函数
    /// </summary>
    public EventMessageService(
        ISqlSugarClient db,
        IQueueProducer queueProducer,
        ILogger<EventMessageService> logger)
    {
        _db = db;
        _queueProducer = queueProducer;
        _logger = logger;
    }

    /// <summary>
    /// 分页查询发布消息列表
    /// </summary>
    public async Task<PaginationResponse<EventbusPublishMessageRecordResponse>> GetPageAsync(GetEventbusPublishMessageRecordRequest request)
    {
        RefAsync<int> total = new();
        var data = await _db.Queryable<EventbusPublishMessageRecord>()
            .WhereIF(!string.IsNullOrEmpty(request.ClientId), x => x.ClientId == request.ClientId)
            .WhereIF(!string.IsNullOrEmpty(request.BizNo), x => x.BizNo == request.BizNo)
            .WhereIF(!string.IsNullOrEmpty(request.EventId), x => x.EventId == request.EventId)
            .WhereIF(!string.IsNullOrEmpty(request.EventName), x => x.EventName == request.EventName)
            .WhereIF(request.Status.HasValue, x => x.Status == request.Status)
            .Select(x => new EventbusPublishMessageRecordResponse()
            {
                Id = x.Id,
                ClientId = x.ClientId,
                BizNo = x.BizNo,
                EventId = x.EventId,
                EventCode = x.EventCode,
                EventName = x.EventName,
                GroupCode = x.GroupCode,
                GroupName = x.GroupName,
                Status = x.Status,
                TryCount = x.TryCount,
                Remark = x.Remark,
                CreatedBy = x.CreatedBy,
                CreatedName = x.CreatedName,
                CreatedTime = x.CreatedTime,
                ProcessedTime = x.ProcessedTime,
                SubscribeRecordCount = SqlFunc.Subqueryable<EventbusSubscribeMessageRecord>()
                    .Where(s => s.EventId == x.EventId)
                    .Count(),
            })
            .OrderByDescending(x => x.CreatedTime)
            .ToPageListAsync(request.PageIndex, request.PageSize, total);
        return new PaginationResponse<EventbusPublishMessageRecordResponse>(request.PageIndex, request.PageSize, data, total);
    }

    /// <summary>
    /// 查询消息事件数据
    /// </summary>
    public async Task<(bool Found, string? EventData)> GetEventDataAsync(string id)
    {
        var record = await _db.Queryable<EventbusPublishMessageRecord>()
            .Where(x => x.Id == id)
            .Select(x => new { x.EventData })
            .FirstAsync();
        if (record == null)
        {
            return (false, null);
        }
        return (true, record.EventData);
    }

    /// <summary>
    /// 获取消息详情及订阅执行记录分页
    /// </summary>
    public async Task<EventMessageDetailResponse?> GetDetailAsync(string id, int pageIndex = 1)
    {
        if (string.IsNullOrEmpty(id))
        {
            return null;
        }
        var publish = await _db.Queryable<EventbusPublishMessageRecord>()
            .Where(x => x.Id == id)
            .FirstAsync();
        if (publish == null)
        {
            return null;
        }

        RefAsync<int> total = new();
        var records = await _db.Queryable<EventbusSubscribeMessageRecord>()
            .Where(x => x.EventId == publish.EventId)
            .Select(x => new EventbusSubscribeMessageRecordResponse()
            {
                Id = x.Id,
                EventId = x.EventId,
                EventCode = x.EventCode,
                EventName = x.EventName,
                SubscribeId = x.SubscribeId,
                SubscribeClientId = x.SubscribeClientId,
                Status = x.Status,
                RequestUrl = x.RequestUrl,
                ResponseStatus = x.ResponseStatus,
                Remark = x.Remark,
                CreatedBy = x.CreatedBy,
                CreatedName = x.CreatedName,
                CreatedTime = x.CreatedTime,
            })
            .OrderByDescending(x => x.CreatedTime)
            .ToPageListAsync(pageIndex, 10, total);
        var page = new PaginationResponse<EventbusSubscribeMessageRecordResponse>(pageIndex, 10, records, total);
        return new EventMessageDetailResponse() { Publish = publish, Records = page };
    }

    /// <summary>
    /// 分页查询订阅应用执行记录
    /// </summary>
    public async Task<PaginationResponse<EventbusSubscribeMessageRecordResponse>> GetSubscribeRecordsAsync(GetEventbusSubscribeMessageRecordRequest request)
    {
        RefAsync<int> total = new();
        var data = await _db.Queryable<EventbusSubscribeMessageRecord>()
            .WhereIF(!string.IsNullOrEmpty(request.SubscribeClientId), x => x.SubscribeClientId == request.SubscribeClientId)
            .WhereIF(!string.IsNullOrEmpty(request.EventId), x => x.EventId == request.EventId)
            .WhereIF(!string.IsNullOrEmpty(request.EventName), x => x.EventName == request.EventName)
            .WhereIF(request.Status.HasValue, x => x.Status == request.Status)
            .Select(x => new EventbusSubscribeMessageRecordResponse()
            {
                Id = x.Id,
                EventId = x.EventId,
                EventCode = x.EventCode,
                EventName = x.EventName,
                SubscribeId = x.SubscribeId,
                SubscribeClientId = x.SubscribeClientId,
                Status = x.Status,
                RequestUrl = x.RequestUrl,
                ResponseStatus = x.ResponseStatus,
                Remark = x.Remark,
                CreatedBy = x.CreatedBy,
                CreatedName = x.CreatedName,
                CreatedTime = x.CreatedTime,
            })
            .OrderByDescending(x => x.CreatedTime)
            .ToPageListAsync(request.PageIndex, request.PageSize, total);
        return new PaginationResponse<EventbusSubscribeMessageRecordResponse>(request.PageIndex, request.PageSize, data, total);
    }

    /// <summary>
    /// 查询订阅应用执行记录详情
    /// </summary>
    public async Task<EventbusSubscribeMessageRecordResponse?> GetSubscribeRecordDetailAsync(string id)
    {
        return await _db.Queryable<EventbusSubscribeMessageRecord>()
            .Where(x => x.Id == id)
            .Select(x => new EventbusSubscribeMessageRecordResponse()
            {
                EventName = x.EventName,
                EventCode = x.EventCode,
                EventId = x.EventId,
                SubscribeClientId = x.SubscribeClientId,
                RequestUrl = x.RequestUrl,
                RequestContent = x.RequestContent,
                ResponseStatus = x.ResponseStatus,
                ResponseContent = x.ResponseContent,
                Remark = x.Remark,
                Status = x.Status,
            })
            .FirstAsync();
    }

    /// <summary>
    /// 重试发布单条消息
    /// </summary>
    public async Task<bool> RetryAsync(string id, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(id))
        {
            return false;
        }
        var record = await _db.Queryable<EventbusPublishMessageRecord>()
            .Where(x => x.Id == id)
            .FirstAsync();
        if (record == null)
        {
            return false;
        }

        var groupMap = await LoadGroupMapAsync(new[] { record.EventCode });
        await RetryRecordAsync(record, groupMap, ct);
        return true;
    }

    /// <summary>
    /// 批量重试发布消息
    /// </summary>
    public async Task<(int SuccessCount, int TotalCount)> BatchRetryAsync(List<string> ids, CancellationToken ct = default)
    {
        var selected = (ids ?? new List<string>())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct()
            .Take(200)
            .ToList();
        if (selected.Count == 0)
        {
            throw new BusOperationException("请先勾选要重试的消息");
        }

        var records = await _db.Queryable<EventbusPublishMessageRecord>()
            .Where(x => selected.Contains(x.Id))
            .ToListAsync();
        if (records.Count == 0)
        {
            throw new BusOperationException("未找到所选消息");
        }

        var groupMap = await LoadGroupMapAsync(records.Select(x => x.EventCode));
        var successCount = 0;
        foreach (var record in records)
        {
            if (ct.IsCancellationRequested)
            {
                break;
            }
            try
            {
                await RetryRecordAsync(record, groupMap, ct);
                successCount++;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "【事件消息】，批量重试失败，消息id：{EventId}", record.EventId);
            }
        }
        return (successCount, records.Count);
    }

    private async Task RetryRecordAsync(EventbusPublishMessageRecord record,
        IReadOnlyDictionary<string, string> groupMap, CancellationToken ct)
    {
        await _db.Updateable<EventbusPublishMessageRecord>()
            .SetColumns(x => x.Status == (int)EventStatusEnums.Unprocessed)
            .SetColumns(x => x.TryCount == (record.TryCount ?? 0) + 1)
            .SetColumns(x => x.ClaimToken == "")
            .SetColumns(x => x.ClaimExpireTime == null)
            .SetColumns(x => x.NextRetryTime == null)
            .Where(x => x.Id == record.Id)
            .ExecuteCommandAsync(ct);

        if (groupMap.TryGetValue(record.EventCode ?? string.Empty, out var groupCode))
        {
            await _queueProducer.EnqueueAsync(groupCode, record.EventCode, record.EventId, record.EventData, ct);
        }
        _logger.LogInformation("{ServiceDesc}，消息重试已重新入队，EventId：{EventId}", ServiceDesc, record.EventId);
    }

    private async Task<Dictionary<string, string>> LoadGroupMapAsync(IEnumerable<string> eventCodes)
    {
        var codes = (eventCodes ?? Enumerable.Empty<string>())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct()
            .ToList();
        var map = new Dictionary<string, string>();
        if (codes.Count == 0)
        {
            return map;
        }
        var registers = await _db.Queryable<EventbusRegisterList>()
            .Where(x => codes.Contains(x.EventCode))
            .ToListAsync();
        foreach (var register in registers)
        {
            if (!string.IsNullOrWhiteSpace(register.EventCode) && !map.ContainsKey(register.EventCode))
            {
                map[register.EventCode] = register.GroupCode;
            }
        }
        return map;
    }
}
