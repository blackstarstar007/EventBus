using DotNetCore.EventBus.IServices;
using DotNetCore.EventBus.Dto;
using DotNetCore.EventBus.Infrastructure.Filter;
using DotNetCore.EventBus.Infrastructure.IdGenerate;
using DotNetCore.EventBus.Infrastructure.Models;
using GroupOrder.EventBus.Worker.Host;
using Microsoft.Extensions.Logging;
using SqlSugar;

namespace DotNetCore.EventBus.Services;

/// <summary>
/// 事件分组服务
/// </summary>
public class EventGroupService : IEventGroupService
{
    private const string ServiceDesc = "【事件总线】";

    private readonly ISqlSugarClient _db;
    private readonly IGroupConsumerManager _groupConsumerManager;
    private readonly ILogger<EventGroupService> _logger;

    /// <summary>
    /// 构造函数
    /// </summary>
    public EventGroupService(
        ISqlSugarClient db,
        IGroupConsumerManager groupConsumerManager,
        ILogger<EventGroupService> logger)
    {
        _db = db;
        _groupConsumerManager = groupConsumerManager;
        _logger = logger;
    }

    /// <summary>
    /// 分页查询事件分组列表
    /// </summary>
    public async Task<PaginationResponse<EventbusGroupResponse>> GetPageAsync(EventbusGroupRequest request)
    {
        RefAsync<int> total = new();
        var data = await _db.Queryable<EventbusGroup>()
            .WhereIF(!string.IsNullOrEmpty(request.GroupName), x => x.GroupName == request.GroupName)
            .Select(x => new EventbusGroupResponse()
            {
                Id = x.Id,
                GroupCode = x.GroupCode,
                GroupName = x.GroupName,
                Sort = x.Sort,
                CreatedBy = x.CreatedBy,
                CreatedName = x.CreatedName,
                CreatedTime = x.CreatedTime,
                IsRunning = SqlFunc.IIF(x.IsRunning == true, true, false),
                IsBuiltIn = SqlFunc.IIF(x.IsBuiltIn == true, true, false),
            })
            .OrderByDescending(x => x.CreatedTime)
            .ToPageListAsync(request.PageIndex, request.PageSize, total);
        return new PaginationResponse<EventbusGroupResponse>(request.PageIndex, request.PageSize, data, total);
    }

    /// <summary>
    /// 启动分组消费
    /// </summary>
    public async Task<string> StartAsync(string id, CancellationToken ct = default)
    {
        var group = await _db.Queryable<EventbusGroup>()
            .Where(x => x.Id == id)
            .FirstAsync();
        if (group == null)
        {
            throw new BusOperationException("分组不存在");
        }
        var topics = await _db.Queryable<EventbusRegisterList>()
            .Where(x => x.GroupCode == group.GroupCode)
            .Select(x => x.EventCode)
            .ToListAsync();
        var (ok, message) = await _groupConsumerManager.StartAsync(group.GroupCode, topics);
        if (!ok)
        {
            throw new BusOperationException(message);
        }
        group.IsRunning = true;
        await _db.Updateable(group)
            .UpdateColumns(x => new { x.IsRunning })
            .ExecuteCommandAsync(ct);
        _logger.LogInformation("{ServiceDesc}，启动分组消费成功，GroupCode：{GroupCode}，Message：{Message}", ServiceDesc, group.GroupCode, message);
        return $"分组【{group.GroupName}】{message}";
    }

    /// <summary>
    /// 停止分组消费
    /// </summary>
    public async Task<string> StopAsync(string id, CancellationToken ct = default)
    {
        var group = await _db.Queryable<EventbusGroup>()
            .Where(x => x.Id == id)
            .FirstAsync();
        if (group == null)
        {
            throw new BusOperationException("分组不存在");
        }
        var (ok, message) = await _groupConsumerManager.StopAsync(group.GroupCode);
        group.IsRunning = false;
        await _db.Updateable(group)
            .UpdateColumns(x => new { x.IsRunning })
            .ExecuteCommandAsync(ct);
        _logger.LogInformation("{ServiceDesc}，停止分组消费，GroupCode：{GroupCode}，Message：{Message}", ServiceDesc, group.GroupCode, message);
        return ok ? $"分组【{group.GroupName}】{message}" : $"分组【{group.GroupName}】已停止";
    }

    /// <summary>
    /// 获取分组运行日志视图模型
    /// </summary>
    public async Task<EventbusGroupLogResponse?> GetLogsViewModelAsync(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return null;
        }
        var group = await _db.Queryable<EventbusGroup>()
            .Where(x => x.Id == id)
            .FirstAsync();
        if (group == null)
        {
            return null;
        }
        return new EventbusGroupLogResponse
        {
            Group = group,
            IsRunning = group.IsRunning == true,
            Logs = _groupConsumerManager.GetLogs(group.GroupCode).ToList(),
        };
    }

    /// <summary>
    /// 获取分组运行状态与运行日志
    /// </summary>
    public async Task<(bool IsRunning, IReadOnlyList<EventbusGroupLog> Logs)> GetLogsAsync(string groupCode, int take = 200)
    {
        var group = await _db.Queryable<EventbusGroup>()
            .Where(x => x.GroupCode == groupCode)
            .FirstAsync();
        var logs = _groupConsumerManager.GetLogs(groupCode, take);
        return (group?.IsRunning == true, logs);
    }

    /// <summary>
    /// 新增事件分组
    /// </summary>
    public async Task CreateAsync(EventbusGroupCreateRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.GroupCode))
        {
            throw new BusOperationException("分组编码不能为空");
        }
        if (string.IsNullOrWhiteSpace(request.GroupName))
        {
            throw new BusOperationException("分组名称不能为空");
        }
        var isExists = await _db.Queryable<EventbusGroup>()
            .Where(x => x.GroupCode == request.GroupCode)
            .AnyAsync();
        if (isExists)
        {
            throw new BusOperationException("分组编码已存在");
        }
        var model = new EventbusGroup
        {
            Id = IdGenerateExtension.NewSequentialGuid(),
            GroupCode = request.GroupCode,
            GroupName = request.GroupName,
            Sort = request.Sort,
            Remark = request.Remark,
            CreatedBy = "1",
            CreatedName = "1",
            CreatedTime = DateTime.Now
        };
        var result = await _db.Insertable<EventbusGroup>(model).ExecuteCommandAsync(ct);
        if (result <= 0)
        {
            throw new BusOperationException("创建失败");
        }
        _logger.LogInformation("{ServiceDesc}，新增事件分组成功，GroupCode：{GroupCode}", ServiceDesc, model.GroupCode);
    }

    /// <summary>
    /// 获取可编辑的事件分组
    /// </summary>
    public async Task<EventbusGroup?> GetEditableAsync(string id)
    {
        var model = await _db.Queryable<EventbusGroup>()
            .Where(x => x.Id == id)
            .FirstAsync();
        if (model == null)
        {
            return null;
        }
        if (model.IsBuiltIn == true)
        {
            throw new BusOperationException("默认事件分组不允许编辑");
        }
        return model;
    }

    /// <summary>
    /// 编辑事件分组
    /// </summary>
    public async Task UpdateAsync(EventbusGroup model, EventbusGroupEditRequest request, CancellationToken ct = default)
    {
        if (model.IsBuiltIn == true)
        {
            throw new BusOperationException("默认事件分组不允许编辑");
        }
        if (string.IsNullOrEmpty(request.GroupCode))
        {
            throw new BusOperationException("分组编码不能为空");
        }
        if (string.IsNullOrEmpty(request.GroupName))
        {
            throw new BusOperationException("分组名称不能为空");
        }
        var isExists = await _db.Queryable<EventbusGroup>()
            .Where(x => x.GroupCode == request.GroupCode && x.Id != request.Id)
            .AnyAsync();
        if (isExists)
        {
            throw new BusOperationException("分组编码已存在");
        }
        model.GroupCode = request.GroupCode;
        model.GroupName = request.GroupName;
        model.Sort = request.Sort;
        model.Remark = request.Remark;
        var result = await _db.Updateable(model).ExecuteCommandAsync(ct);
        if (result <= 0)
        {
            throw new BusOperationException("保存失败");
        }
        _logger.LogInformation("{ServiceDesc}，编辑事件分组成功，Id：{Id}，GroupCode：{GroupCode}", ServiceDesc, model.Id, model.GroupCode);
    }

    /// <summary>
    /// 获取事件分组详情
    /// </summary>
    public async Task<EventbusGroup?> GetByIdAsync(string id)
    {
        return await _db.Queryable<EventbusGroup>()
            .Where(x => x.Id == id)
            .FirstAsync();
    }

    /// <summary>
    /// 删除事件分组
    /// </summary>
    public async Task DeleteAsync(string id, CancellationToken ct = default)
    {
        var group = await _db.Queryable<EventbusGroup>()
            .Where(x => x.Id == id)
            .FirstAsync();
        if (group == null)
        {
            throw new BusOperationException("分组不存在");
        }
        if (group.IsBuiltIn == true)
        {
            throw new BusOperationException("内置事件分组不允许删除");
        }
        var result = await _db.Deleteable<EventbusGroup>(id).ExecuteCommandAsync(ct);
        if (result <= 0)
        {
            throw new BusOperationException("删除失败");
        }
        _logger.LogInformation("{ServiceDesc}，删除事件分组成功，Id：{Id}，GroupCode：{GroupCode}", ServiceDesc, id, group.GroupCode);
    }
}
