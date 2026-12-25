using System.Text.Encodings.Web;
using System.Text.Json;
using DotNetCore.EventBus.Infrastructure.Abstractions;
using DotNetCore.EventBus.IServices;
using DotNetCore.EventBus.Dto;
using DotNetCore.EventBus.Infrastructure.Encrypt;
using DotNetCore.EventBus.Infrastructure.IdGenerate;
using DotNetCore.EventBus.Infrastructure.Models;
using DotNetCore.EventBus.Infrastructure.Results;
using Microsoft.Extensions.Logging;
using SqlSugar;
using DotNetCore.EventBus.Infrastructure.Exceptions;

namespace DotNetCore.EventBus.Services;

/// <summary>
/// 注册事件服务
/// </summary>
public class EventRegisterService : IEventRegisterService
{
    private const string ServiceDesc = "【事件总线】";

    private static readonly JsonSerializerOptions _signJsonOptions = new JsonSerializerOptions
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly ISqlSugarClient _db;
    private readonly IEventPublishService _eventPublishService;
    private readonly ILogger<EventRegisterService> _logger;

    /// <summary>
    /// 构造函数
    /// </summary>
    public EventRegisterService(
        ISqlSugarClient db,
        IEventPublishService eventPublishService,
        ILogger<EventRegisterService> logger)
    {
        _db = db;
        _eventPublishService = eventPublishService;
        _logger = logger;
    }

    /// <summary>
    /// 分页查询注册事件列表
    /// </summary>
    public async Task<PaginationResponse<QueryEventbusRegisterListResponse>> GetPageAsync(GetEventbusRegisterListRequest request)
    {
        RefAsync<int> total = new();
        var data = await _db.Queryable<EventbusRegisterList>()
            .WhereIF(!string.IsNullOrEmpty(request.EventCode), x => x.EventCode == request.EventCode)
            .WhereIF(!string.IsNullOrEmpty(request.EventName), x => x.EventName == request.EventName)
            .WhereIF(!string.IsNullOrEmpty(request.GroupCode), x => x.GroupCode == request.GroupCode)
            .Select(x => new QueryEventbusRegisterListResponse()
            {
                Id = x.Id,
                EventCode = x.EventCode,
                EventName = x.EventName,
                EventParams = x.EventParams,
                GroupCode = x.GroupCode,
                GroupName = x.GroupName,
                CreatedTime = x.CreatedTime,
                Extend = x.Extend,
            })
            .OrderByDescending(x => x.CreatedTime)
            .ToPageListAsync(request.PageIndex, request.PageSize, total);
        return new PaginationResponse<QueryEventbusRegisterListResponse>(request.PageIndex, request.PageSize, data, total);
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
    /// 获取注册事件记录
    /// </summary>
    public async Task<EventbusRegisterList?> GetByIdAsync(string id)
    {
        return await _db.Queryable<EventbusRegisterList>()
            .Where(x => x.Id == id)
            .FirstAsync();
    }

    /// <summary>
    /// 获取发布消息页面数据
    /// </summary>
    public async Task<EventbusRegisterPublishResponse?> GetPublishViewModelAsync(string id)
    {
        var register = await _eventPublishService.GetRegisterByIdAsync(id);
        if (register == null)
        {
            return null;
        }
        var applications = await GetApplicationsAsync();
        return new EventbusRegisterPublishResponse
        {
            Register = register,
            Applications = applications,
            Request = new EventbusRegisterPublishRequest
            {
                RegisterId = register.Id,
                ClientId = "eventbus",
                EventId = IdGenerateExtension.NewSequentialGuid(),
                BizNo = GenerateBizNo(),
                EventData = register.EventParams,
            },
        };
    }

    /// <summary>
    /// 查询可选的发布应用列表
    /// </summary>
    public async Task<List<Applications>> GetApplicationsAsync()
    {
        return await _db.Queryable<Applications>()
            .OrderBy(x => x.ClientId)
            .ToListAsync();
    }

    /// <summary>
    /// 发布注册事件消息
    /// </summary>
    public async Task PublishAsync(EventbusRegisterList register, EventbusRegisterPublishRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(request.ClientId))
        {
            throw new BusinessException("请选择发布应用");
        }
        if (string.IsNullOrWhiteSpace(request.EventData))
        {
            throw new BusinessException("事件数据不能为空");
        }
        await _eventPublishService.PublishAsync(register, new EventPublishCommand
        {
            ClientId = request.ClientId,
            EventId = request.EventId,
            BizNo = request.BizNo,
            EventData = request.EventData,
            Remark = request.Remark,
            CreatedBy = "1",
            CreatedName = "1",
        }, ct);
        _logger.LogInformation("{ServiceDesc}，发布事件消息成功，RegisterId：{RegisterId}，EventId：{EventId}",
            ServiceDesc, register.Id, request.EventId);
    }

    /// <summary>
    /// 模拟发布事件消息（批量生成事件ID与业务编号，默认发布100条）
    /// </summary>
    public async Task<ResultMessage<EventbusRegisterSimulatePublishResponse>> SimulatePublishAsync(EventbusRegisterSimulatePublishRequest request, CancellationToken ct = default)
    {
        var result = new ResultMessage<EventbusRegisterSimulatePublishResponse>();
        if (request == null || string.IsNullOrEmpty(request.RegisterId))
        {
            return result.SetFail("注册事件id不能为空");
        }
        if (string.IsNullOrEmpty(request.ClientId))
        {
            return result.SetFail("请选择发布应用");
        }
        var register = await _eventPublishService.GetRegisterByIdAsync(request.RegisterId);
        if (register == null)
        {
            return result.SetFail("注册事件不存在，无法发布消息");
        }
        var eventData = string.IsNullOrWhiteSpace(request.EventData)
            ? register.EventParams
            : request.EventData;
        if (string.IsNullOrWhiteSpace(eventData))
        {
            return result.SetFail("事件数据不能为空");
        }
        var count = request.Count <= 0 ? 100 : request.Count;
        if (count > 1000)
        {
            return result.SetFail("单次模拟发布数量不能超过1000条");
        }

        var successCount = 0;
        var failCount = 0;
        var batchNo = DateTime.Now.ToString("yyyyMMddHHmmssfff");
        var items = new List<EventbusRegisterSimulatePublishItemResponse>();
        for (var i = 0; i < count; i++)
        {
            if (ct.IsCancellationRequested)
            {
                break;
            }
            var eventId = IdGenerateExtension.NewSequentialGuid();
            var bizNo = $"SIM{batchNo}{i + 1:D4}";
            try
            {
                await _eventPublishService.PublishAsync(register, new EventPublishCommand
                {
                    ClientId = request.ClientId,
                    EventId = eventId,
                    BizNo = bizNo,
                    EventData = eventData,
                    Remark = request.Remark,
                    CreatedBy = "1",
                    CreatedName = "1",
                }, ct);
                successCount++;
                items.Add(new EventbusRegisterSimulatePublishItemResponse
                {
                    Index = i + 1,
                    EventId = eventId,
                    BizNo = bizNo,
                    EventData = eventData,
                    IsSuccess = true,
                });
            }
            catch (Exception ex)
            {
                failCount++;
                items.Add(new EventbusRegisterSimulatePublishItemResponse
                {
                    Index = i + 1,
                    EventId = eventId,
                    BizNo = bizNo,
                    EventData = eventData,
                    IsSuccess = false,
                    ErrorMessage = ex is BusinessException ? ex.Message : "发布失败",
                });
                _logger.LogError(ex, "【事件总线】，模拟发布消息失败，RegisterId：{RegisterId}，序号：{Index}", request.RegisterId, i + 1);
            }
        }
        if (successCount == 0)
        {
            return result.SetFail($"模拟发布消息失败，共 {count} 条全部失败");
        }
        result.SetSuccess(new EventbusRegisterSimulatePublishResponse
        {
            SuccessCount = successCount,
            FailCount = failCount,
            Items = items,
        });
        result.Msg = failCount > 0
            ? $"模拟发布完成，成功 {successCount} 条，失败 {failCount} 条"
            : $"模拟发布完成，成功 {successCount} 条";
        return result;
    }

    /// <summary>
    /// 获取注册事件参数签名
    /// </summary>
    public async Task<EventbusRegisterSignResponse> GetSignAsync(string id, string parameters, string secret)
    {
        if (string.IsNullOrEmpty(id))
        {
            throw new BusinessException("缺少注册事件id");
        }
        var register = await _db.Queryable<EventbusRegisterList>()
            .Where(x => x.Id == id)
            .FirstAsync();
        if (register == null)
        {
            throw new BusinessException("注册事件不存在");
        }

        var raw = string.IsNullOrWhiteSpace(parameters) ? register.EventParams : parameters;
        if (string.IsNullOrWhiteSpace(raw))
        {
            throw new BusinessException("请输入请求参数或配置事件参数示例");
        }

        Dictionary<string, object>? dict;
        try
        {
            dict = JsonSerializer.Deserialize<Dictionary<string, object>>(raw, _signJsonOptions);
        }
        catch
        {
            throw new BusinessException("请求参数不是合法的json对象");
        }
        if (dict == null || dict.Count == 0)
        {
            throw new BusinessException("请求参数不是合法的json对象");
        }

        secret ??= string.Empty;
        var paramList = new List<EventbusRegisterSignParameterResponse>();
        var concat = string.Empty;
        foreach (var item in dict.OrderBy(x => x.Key))
        {
            if (item.Key.ToLower() == "sign")
            {
                continue;
            }
            var value = $"{item.Value}";
            paramList.Add(new EventbusRegisterSignParameterResponse { Key = item.Key.ToLower(), Value = value });
            concat += $"{item.Key.ToLower()}={value}&";
        }
        var signData = concat + secret;
        var sign = EncryptExtension.GetSignMd5(dict, secret);
        return new EventbusRegisterSignResponse
        {
            EventName = register.EventName,
            EventCode = register.EventCode,
            Raw = raw,
            Parameters = paramList,
            Concat = concat,
            Secret = secret,
            SignData = signData,
            Sign = sign,
        };
    }

    /// <summary>
    /// 计算发布消息签名
    /// </summary>
    public async Task<string> GetPublishSignAsync(string clientId, string eventData)
    {
        if (string.IsNullOrWhiteSpace(clientId))
        {
            throw new BusinessException("发布应用不能为空");
        }
        if (string.IsNullOrWhiteSpace(eventData))
        {
            throw new BusinessException("事件数据不能为空");
        }

        var application = await _db.Queryable<Applications>()
            .Where(x => x.ClientId == clientId)
            .FirstAsync();
        if (application == null || application.Status != 1)
        {
            throw new BusinessException("发布应用不存在或已禁用");
        }

        Dictionary<string, object>? dict;
        try
        {
            dict = JsonSerializer.Deserialize<Dictionary<string, object>>(eventData, _signJsonOptions);
        }
        catch
        {
            throw new BusinessException("事件数据不是合法的json对象");
        }
        if (dict == null || dict.Count == 0)
        {
            throw new BusinessException("事件数据不是合法的json对象");
        }
        return EncryptExtension.GetSignMd5(dict, application.ClientSecret);
    }

    /// <summary>
    /// 新增注册事件
    /// </summary>
    public async Task CreateAsync(EventbusRegisterListCreateRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(request.EventCode))
        {
            throw new BusinessException("事件编码不能为空");
        }
        if (string.IsNullOrEmpty(request.EventName))
        {
            throw new BusinessException("事件名称不能为空");
        }
        if (string.IsNullOrEmpty(request.GroupCode))
        {
            throw new BusinessException("请选择事件分组");
        }
        var group = await _db.Queryable<EventbusGroup>()
            .Where(x => x.GroupCode == request.GroupCode)
            .FirstAsync();
        if (group == null)
        {
            throw new BusinessException("事件分组不存在");
        }
        var isExists = await _db.Queryable<EventbusRegisterList>()
            .Where(x => x.EventName == request.EventName)
            .AnyAsync();
        if (isExists)
        {
            throw new BusinessException("请勿重复注册名称相同的事件");
        }
        var isCodeExists = await _db.Queryable<EventbusRegisterList>()
            .Where(x => x.EventCode == request.EventCode)
            .AnyAsync();
        if (isCodeExists)
        {
            throw new BusinessException("请勿重复注册编码相同的事件");
        }
        var model = new EventbusRegisterList
        {
            Id = IdGenerateExtension.NewSequentialGuid(),
            EventCode = request.EventCode,
            EventName = request.EventName,
            EventParams = request.EventParams,
            GroupCode = group.GroupCode,
            GroupName = group.GroupName,
            CreatedTime = DateTime.Now,
        };
        var result = await _db.Insertable<EventbusRegisterList>(model).ExecuteCommandAsync(ct);
        if (result <= 0)
        {
            throw new BusinessException("注册事件失败");
        }
        _logger.LogInformation("{ServiceDesc}，注册事件成功，Id：{Id}，EventCode：{EventCode}", ServiceDesc, model.Id, model.EventCode);
    }

    /// <summary>
    /// 编辑注册事件
    /// </summary>
    public async Task UpdateAsync(EventbusRegisterList model, EventbusRegisterListEditRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(request.EventCode))
        {
            throw new BusinessException("事件编码不能为空");
        }
        if (string.IsNullOrEmpty(request.EventName))
        {
            throw new BusinessException("事件名称不能为空");
        }
        if (string.IsNullOrEmpty(request.GroupCode))
        {
            throw new BusinessException("请选择事件分组");
        }
        var group = await _db.Queryable<EventbusGroup>()
            .Where(x => x.GroupCode == request.GroupCode)
            .FirstAsync();
        if (group == null)
        {
            throw new BusinessException("事件分组不存在");
        }
        var isExists = await _db.Queryable<EventbusRegisterList>()
            .Where(x => x.EventName == request.EventName && x.Id != request.Id)
            .AnyAsync();
        if (isExists)
        {
            throw new BusinessException("请勿重复注册名称相同的事件");
        }
        var isCodeExists = await _db.Queryable<EventbusRegisterList>()
            .Where(x => x.EventCode == request.EventCode && x.Id != request.Id)
            .AnyAsync();
        if (isCodeExists)
        {
            throw new BusinessException("请勿重复注册编码相同的事件");
        }
        model.EventCode = request.EventCode;
        model.EventName = request.EventName;
        model.EventParams = request.EventParams;
        model.GroupCode = group.GroupCode;
        model.GroupName = group.GroupName;
        var result = await _db.Updateable(model).ExecuteCommandAsync(ct);
        if (result <= 0)
        {
            throw new BusinessException("保存失败");
        }
        _logger.LogInformation("{ServiceDesc}，编辑注册事件成功，Id：{Id}，EventCode：{EventCode}", ServiceDesc, model.Id, model.EventCode);
    }

    /// <summary>
    /// 删除注册事件
    /// </summary>
    public async Task DeleteAsync(string id, CancellationToken ct = default)
    {
        var result = await _db.Deleteable<EventbusRegisterList>()
            .Where(x => x.Id == id)
            .ExecuteCommandAsync(ct);
        if (result <= 0)
        {
            throw new BusinessException("删除失败");
        }
        _logger.LogInformation("{ServiceDesc}，删除注册事件成功，Id：{Id}", ServiceDesc, id);
    }

    private static string GenerateBizNo()
    {
        return "ord_" + Random.Shared.Next(1, 10000).ToString("D4");
    }
}
