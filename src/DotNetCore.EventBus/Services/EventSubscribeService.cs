using DotNetCore.EventBus.IServices;
using DotNetCore.EventBus.Dto;
using DotNetCore.EventBus.Infrastructure.Enums;
using DotNetCore.EventBus.Infrastructure.Filter;
using DotNetCore.EventBus.Infrastructure.IdGenerate;
using DotNetCore.EventBus.Infrastructure.Models;
using DotNetCore.EventBus.Infrastructure.Models.Enums;
using DotNetCore.EventBus.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SqlSugar;
using ICacheService = DotNetCore.EventBus.Infrastructure.Cache.ICacheService;

namespace DotNetCore.EventBus.Services;

/// <summary>
/// 事件订阅服务
/// </summary>
public class EventSubscribeService : IEventSubscribeService
{
    private const string ServiceDesc = "【事件订阅】";

    private readonly ISqlSugarClient _db;
    private readonly ICacheService _cacheService;
    private readonly EventbusOptions _eventbusOptions;
    private readonly ILogger<EventSubscribeService> _logger;

    /// <summary>
    /// 构造函数
    /// </summary>
    public EventSubscribeService(
        ISqlSugarClient db,
        ICacheService cacheService,
        IOptions<EventbusOptions> eventbusOptions,
        ILogger<EventSubscribeService> logger)
    {
        _db = db;
        _cacheService = cacheService;
        _eventbusOptions = eventbusOptions.Value;
        _logger = logger;
    }

    /// <summary>
    /// 分页查询订阅事件列表
    /// </summary>
    public async Task<PaginationResponse<QueryEventbusSubscribeListResponse>> GetPageAsync(GetSubscribeListRequest request)
    {
        RefAsync<int> total = new();
        var data = await _db.Queryable<EventbusSubscribeList>()
            .WhereIF(!string.IsNullOrEmpty(request.EventCode), x => x.EventCode == request.EventCode)
            .WhereIF(!string.IsNullOrEmpty(request.EventName), x => x.EventName == request.EventName)
            .WhereIF(!string.IsNullOrEmpty(request.ClientId), x => x.ClientId == request.ClientId)
            .Select(x => new QueryEventbusSubscribeListResponse()
            {
                Id = x.Id,
                EventCode = x.EventCode,
                EventName = x.EventName,
                ClientId = x.ClientId,
                ClientType = x.ClientType,
                AuthType = x.AuthType,
                ApiTimeout = x.ApiTimeout,
                TokenUrl = x.TokenUrl,
                ApiUrl = x.ApiUrl,
                TokenCacheDuration = x.TokenCacheDuration,
                IsValidToken = x.IsValidToken,
                Remark = x.Remark,
                CreatedBy = x.CreatedBy,
                CreatedName = x.CreatedName,
                CreatedTime = x.CreatedTime,
                Extend = x.Extend,
            })
            .OrderByDescending(x => x.CreatedTime)
            .ToPageListAsync(request.PageIndex, request.PageSize, total);
        return new PaginationResponse<QueryEventbusSubscribeListResponse>(request.PageIndex, request.PageSize, data, total);
    }

    /// <summary>
    /// 查询全部事件分组
    /// </summary>
    public async Task<List<EventbusGroup>> GetGroupsAsync()
    {
        return await _db.Queryable<EventbusGroup>()
            .OrderBy(x => x.Sort)
            .ToListAsync();
    }

    /// <summary>
    /// 查询全部应用
    /// </summary>
    public async Task<List<Applications>> GetApplicationsAsync()
    {
        return await _db.Queryable<Applications>()
            .OrderBy(x => x.ClientId)
            .ToListAsync();
    }

    /// <summary>
    /// 根据分组查询可订阅的注册事件
    /// </summary>
    public async Task<List<QueryEventbusRegisterListResponse>> GetRegisterEventsAsync(string groupCode)
    {
        if (string.IsNullOrEmpty(groupCode))
        {
            return new List<QueryEventbusRegisterListResponse>();
        }
        return await _db.Queryable<EventbusRegisterList>()
            .Where(x => x.GroupCode == groupCode)
            .OrderBy(x => x.EventName)
            .Select(x => new QueryEventbusRegisterListResponse()
            {
                Id = x.Id,
                EventCode = x.EventCode,
                EventName = x.EventName,
                GroupCode = x.GroupCode,
                GroupName = x.GroupName,
                EventParams = x.EventParams,
            })
            .ToListAsync();
    }

    /// <summary>
    /// 新增订阅事件
    /// </summary>
    public async Task CreateAsync(EventbusSubscribeListCreateRequest request, CancellationToken ct = default)
    {
        var isValidToken = request.IsValidToken ?? false;
        if (string.IsNullOrEmpty(request.GroupCode))
        {
            throw new BusOperationException("请选择事件分组");
        }
        if (string.IsNullOrEmpty(request.EventCode) || string.IsNullOrEmpty(request.EventName))
        {
            throw new BusOperationException("请选择要订阅的事件");
        }
        var register = await _db.Queryable<EventbusRegisterList>()
            .Where(x => x.GroupCode == request.GroupCode && x.EventCode == request.EventCode && x.EventName == request.EventName)
            .FirstAsync();
        if (register == null)
        {
            throw new BusOperationException("所选事件不存在，请重新选择");
        }
        if (string.IsNullOrEmpty(request.ClientId))
        {
            throw new BusOperationException("请选择订阅应用");
        }
        var application = await _db.Queryable<Applications>()
            .Where(x => x.ClientId == request.ClientId)
            .FirstAsync();
        if (application == null)
        {
            throw new BusOperationException("所选订阅应用不存在");
        }
        if (string.IsNullOrEmpty(request.ApiUrl))
        {
            throw new BusOperationException("订阅api地址不能为空");
        }
        if (isValidToken && string.IsNullOrEmpty(request.TokenUrl))
        {
            throw new BusOperationException("订阅token地址不能为空");
        }
        var isExists = await _db.Queryable<EventbusSubscribeList>()
            .Where(x => x.ClientId == request.ClientId && x.EventName == request.EventName)
            .AnyAsync();
        if (isExists)
        {
            throw new BusOperationException("请勿重复订阅");
        }

        var model = new EventbusSubscribeList
        {
            Id = IdGenerateExtension.NewSequentialGuid(),
            EventCode = register.EventCode,
            EventName = register.EventName,
            // 订阅应用固定为外部应用，由订阅方回调地址接收事件
            ClientType = (int)ClientTypeEnums.External,
            ClientId = request.ClientId,
            // 认证方式默认签名
            AuthType = request.AuthType ?? (int)EventbusAuthType.SignMd5,
            TokenUrl = request.TokenUrl?.Trim(),
            ApiUrl = request.ApiUrl?.Trim(),
            TokenCacheDuration = request.TokenCacheDuration ?? 86400M,
            ApiTimeout = request.ApiTimeout ?? 3000,
            IsValidToken = isValidToken,
            Remark = request.Remark,
            CreatedBy = "1",
            CreatedName = "1",
            CreatedTime = DateTime.Now,
        };
        var result = await _db.Insertable<EventbusSubscribeList>(model).ExecuteCommandAsync(ct);
        if (result <= 0)
        {
            throw new BusOperationException("订阅失败");
        }
        await RemoveCacheAsync(request.EventName);
        _logger.LogInformation("{ServiceDesc}，新增订阅成功，Id：{Id}，EventName：{EventName}，ClientId：{ClientId}",
            ServiceDesc, model.Id, model.EventName, model.ClientId);
    }

    /// <summary>
    /// 获取订阅事件记录
    /// </summary>
    public async Task<EventbusSubscribeList?> GetByIdAsync(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return null;
        }
        return await _db.Queryable<EventbusSubscribeList>()
            .Where(x => x.Id == id)
            .FirstAsync();
    }

    /// <summary>
    /// 按事件编码和名称查询注册事件
    /// </summary>
    public async Task<EventbusRegisterList?> GetRegisterByEventAsync(string eventCode, string eventName)
    {
        return await _db.Queryable<EventbusRegisterList>()
            .Where(x => x.EventCode == eventCode && x.EventName == eventName)
            .FirstAsync();
    }

    /// <summary>
    /// 编辑订阅事件
    /// </summary>
    public async Task UpdateAsync(EventbusSubscribeList model, EventbusSubscribeListEditRequest request, CancellationToken ct = default)
    {
        var isValidToken = request.IsValidToken ?? true;
        if (string.IsNullOrEmpty(request.GroupCode))
        {
            throw new BusOperationException("请选择事件分组");
        }
        if (string.IsNullOrEmpty(request.EventCode) || string.IsNullOrEmpty(request.EventName))
        {
            throw new BusOperationException("请选择要订阅的事件");
        }
        var register = await _db.Queryable<EventbusRegisterList>()
            .Where(x => x.GroupCode == request.GroupCode && x.EventCode == request.EventCode && x.EventName == request.EventName)
            .FirstAsync();
        if (register == null)
        {
            throw new BusOperationException("所选事件不存在，请重新选择");
        }
        if (string.IsNullOrEmpty(request.ClientId))
        {
            throw new BusOperationException("请选择订阅应用");
        }
        var application = await _db.Queryable<Applications>()
            .Where(x => x.ClientId == request.ClientId)
            .FirstAsync();
        if (application == null)
        {
            throw new BusOperationException("所选订阅应用不存在");
        }
        if (string.IsNullOrEmpty(request.ApiUrl))
        {
            throw new BusOperationException("回调api地址不能为空");
        }
        if (isValidToken && string.IsNullOrEmpty(request.TokenUrl))
        {
            throw new BusOperationException("获取token地址不能为空");
        }
        var isExists = await _db.Queryable<EventbusSubscribeList>()
            .Where(x => x.ClientId == request.ClientId && x.EventName == request.EventName && x.Id != request.Id)
            .AnyAsync();
        if (isExists)
        {
            throw new BusOperationException("请勿重复订阅");
        }

        var oldEventName = model.EventName;
        model.EventCode = register.EventCode;
        model.EventName = register.EventName;
        // 订阅应用固定为外部应用，与创建逻辑保持一致
        model.ClientType = (int)ClientTypeEnums.External;
        model.ClientId = request.ClientId;
        model.AuthType = request.AuthType ?? (int)EventbusAuthType.SignMd5;
        model.TokenUrl = request.TokenUrl?.Trim();
        model.ApiUrl = request.ApiUrl?.Trim();
        model.TokenCacheDuration = request.TokenCacheDuration ?? 86400M;
        model.ApiTimeout = request.ApiTimeout ?? 3000;
        model.IsValidToken = isValidToken;
        model.Remark = request.Remark;
        model.ModifiedBy = "1";
        model.ModifiedName = "1";
        model.ModifiedTime = DateTime.Now;
        var result = await _db.Updateable(model).ExecuteCommandAsync(ct);
        if (result <= 0)
        {
            throw new BusOperationException("保存失败");
        }
        await RemoveCacheAsync(oldEventName, request.EventName);
        _logger.LogInformation("{ServiceDesc}，编辑订阅成功，Id：{Id}，EventName：{EventName}，ClientId：{ClientId}",
            ServiceDesc, model.Id, model.EventName, model.ClientId);
    }

    /// <summary>
    /// 删除订阅事件
    /// </summary>
    public async Task<bool> DeleteAsync(string id, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(id))
        {
            return false;
        }
        var model = await GetByIdAsync(id);
        if (model == null)
        {
            return false;
        }
        var result = await _db.Deleteable<EventbusSubscribeList>()
            .Where(x => x.Id == id)
            .ExecuteCommandAsync(ct);
        if (result <= 0)
        {
            throw new BusOperationException("删除失败");
        }
        await RemoveCacheAsync(model.EventName);
        _logger.LogInformation("{ServiceDesc}，删除订阅成功，Id：{Id}，EventName：{EventName}", ServiceDesc, model.Id, model.EventName);
        return true;
    }

    private async Task RemoveCacheAsync(params string[] eventNames)
    {
        var keys = eventNames
            .Where(x => !string.IsNullOrEmpty(x))
            .Distinct()
            .SelectMany(eventName => new[]
            {
                $"{_eventbusOptions.Prefix}:EventBus:{eventName}",
                $"{_eventbusOptions.Prefix}:EventBus:SubscribeEventList_{eventName}"
            })
            .ToArray();
        foreach (var key in keys)
        {
            await _cacheService.RemoveAsync(key);
        }
    }
}
