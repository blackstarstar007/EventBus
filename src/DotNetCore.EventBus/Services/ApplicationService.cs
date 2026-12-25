using System.Security.Cryptography;
using DotNetCore.EventBus.IServices;
using DotNetCore.EventBus.Dto;
using DotNetCore.EventBus.Infrastructure.Filter;
using DotNetCore.EventBus.Infrastructure.Models;
using Microsoft.Extensions.Logging;
using SqlSugar;

namespace DotNetCore.EventBus.Services;

/// <summary>
/// 应用管理服务
/// </summary>
public class ApplicationService : IApplicationService
{
    private const string ServiceDesc = "【事件总线】";

    private readonly ISqlSugarClient _db;
    private readonly ILogger<ApplicationService> _logger;

    /// <summary>
    /// 构造函数
    /// </summary>
    public ApplicationService(ISqlSugarClient db, ILogger<ApplicationService> logger)
    {
        _db = db;
        _logger = logger;
    }

    /// <summary>
    /// 分页查询应用列表
    /// </summary>
    public async Task<PaginationResponse<ApplicationResponse>> GetPageAsync(ApplicationRequest request)
    {
        RefAsync<int> total = new();
        var data = await _db.Queryable<Applications>()
            .WhereIF(!string.IsNullOrEmpty(request.ClientId), x => x.ClientId.Contains(request.ClientId))
            .WhereIF(request.Status.HasValue, x => x.Status == request.Status)
            .Select(x => new ApplicationResponse()
            {
                Id = x.Id,
                AppDescription = x.AppDescription,
                ClientId = x.ClientId,
                ClientSecret = x.ClientSecret,
                Status = x.Status,
                CreatedName = x.CreatedName,
                CreatedTime = x.CreatedTime,
                ModifiedTime = x.ModifiedTime,
            })
            .OrderByDescending(x => x.Id)
            .ToPageListAsync(request.PageIndex, request.PageSize, total);
        return new PaginationResponse<ApplicationResponse>(request.PageIndex, request.PageSize, data, total);
    }

    /// <summary>
    /// 新增应用
    /// </summary>
    public async Task CreateAsync(ApplicationCreateRequest request, CancellationToken ct = default)
    {
        var clientId = request.ClientId?.Trim();
        if (string.IsNullOrEmpty(clientId))
        {
            throw new BusOperationException("应用ID不能为空");
        }
        if (clientId.Any(char.IsWhiteSpace))
        {
            throw new BusOperationException("应用ID不能包含空格");
        }
        if (await IsClientIdExistsAsync(clientId))
        {
            throw new BusOperationException("应用ID已存在");
        }

        var model = new Applications()
        {
            AppDescription = request.AppDescription,
            ClientId = clientId,
            ClientSecret = GenerateClientSecret(),
            Status = request.Status,
            Remark = request.Remark,
            CreatedBy = "1",
            CreatedName = "1",
            CreatedTime = DateTime.Now,
        };
        var result = await _db.Insertable(model).ExecuteCommandAsync(ct);
        if (result <= 0)
        {
            throw new BusOperationException("创建失败");
        }
        _logger.LogInformation("{ServiceDesc}，创建应用成功，ClientId：{ClientId}", ServiceDesc, model.ClientId);
    }

    /// <summary>
    /// 获取应用编辑信息
    /// </summary>
    public async Task<ApplicationEditRequest?> GetEditAsync(long id)
    {
        var model = await _db.Queryable<Applications>()
            .Where(x => x.Id == id)
            .FirstAsync();
        if (model == null)
        {
            return null;
        }
        return new ApplicationEditRequest()
        {
            Id = model.Id,
            AppDescription = model.AppDescription,
            ClientId = model.ClientId,
            Status = model.Status,
            Remark = model.Remark,
        };
    }

    /// <summary>
    /// 编辑应用
    /// </summary>
    public async Task<bool> EditAsync(ApplicationEditRequest request, CancellationToken ct = default)
    {
        var model = await _db.Queryable<Applications>()
            .Where(x => x.Id == request.Id)
            .FirstAsync();
        if (model == null)
        {
            return false;
        }

        var clientId = request.ClientId?.Trim();
        if (string.IsNullOrEmpty(clientId))
        {
            throw new BusOperationException("应用ID不能为空");
        }
        if (clientId.Any(char.IsWhiteSpace))
        {
            throw new BusOperationException("应用ID不能包含空格");
        }
        if (await IsClientIdExistsAsync(clientId, request.Id))
        {
            throw new BusOperationException("应用ID已存在");
        }

        model.AppDescription = request.AppDescription;
        model.ClientId = clientId;
        if (request.RegenerateSecret)
        {
            model.ClientSecret = GenerateClientSecret();
        }
        model.Status = request.Status;
        model.Remark = request.Remark;
        model.ModifiedBy = "1";
        model.ModifiedName = "1";
        model.ModifiedTime = DateTime.Now;
        var result = await _db.Updateable(model).ExecuteCommandAsync(ct);
        if (result <= 0)
        {
            throw new BusOperationException("保存失败");
        }
        _logger.LogInformation("{ServiceDesc}，编辑应用成功，Id：{Id}，ClientId：{ClientId}", ServiceDesc, model.Id, model.ClientId);
        return true;
    }

    /// <summary>
    /// 获取应用详情
    /// </summary>
    public async Task<Applications?> GetDetailAsync(long id)
    {
        return await _db.Queryable<Applications>()
            .Where(x => x.Id == id)
            .FirstAsync();
    }

    /// <summary>
    /// 删除应用
    /// </summary>
    public async Task<bool> DeleteAsync(long id, CancellationToken ct = default)
    {
        var model = await _db.Queryable<Applications>()
            .Where(x => x.Id == id)
            .FirstAsync();
        if (model == null)
        {
            return false;
        }
        var isUsed = await _db.Queryable<EventbusSubscribeList>()
            .Where(x => x.ClientId == model.ClientId)
            .AnyAsync();
        if (isUsed)
        {
            throw new BusOperationException("该应用已被订阅事件使用，不能删除");
        }
        var result = await _db.Deleteable<Applications>()
            .Where(x => x.Id == id)
            .ExecuteCommandAsync(ct);
        if (result <= 0)
        {
            throw new BusOperationException("删除失败");
        }
        _logger.LogInformation("{ServiceDesc}，删除应用成功，Id：{Id}，ClientId：{ClientId}", ServiceDesc, id, model.ClientId);
        return true;
    }

    private async Task<bool> IsClientIdExistsAsync(string clientId, long excludeId = 0)
    {
        return await _db.Queryable<Applications>()
            .Where(x => x.ClientId == clientId && x.Id != excludeId)
            .AnyAsync();
    }

    private static string GenerateClientSecret()
    {
        return Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
    }
}
