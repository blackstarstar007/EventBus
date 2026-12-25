using DotNetCore.EventBus.Infrastructure.Abstractions;
using DotNetCore.EventBus.IServices;
using DotNetCore.EventBus.Dto;
using DotNetCore.EventBus.Infrastructure.Filter;
using DotNetCore.EventBus.Infrastructure.Models;
using DotNetCore.EventBus.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SqlSugar;

namespace DotNetCore.EventBus.Services;

/// <summary>
/// 事件总线对外接口服务
/// </summary>
public class EventBusOpenApiService : IEventBusOpenApiService
{
    private readonly ISqlSugarClient _db;
    private readonly EventbusOptions _eventbusOptions;
    private readonly IEventPublishService _eventPublishService;
    private readonly ILogger<EventBusOpenApiService> _logger;

    /// <summary>
    /// 构造函数
    /// </summary>
    public EventBusOpenApiService(
        ISqlSugarClient db,
        IOptions<EventbusOptions> eventbusOptions,
        IEventPublishService eventPublishService,
        ILogger<EventBusOpenApiService> logger)
    {
        _db = db;
        _eventbusOptions = eventbusOptions.Value;
        _eventPublishService = eventPublishService;
        _logger = logger;
    }

    /// <summary>
    /// 发布事件消息
    /// </summary>
    public async Task PublishAsync(EventBusPublishRequest request, CancellationToken ct = default)
    {
        _logger.LogInformation("【事件总线】，发送事件消息，{@request}", request);
        if (string.IsNullOrEmpty(request.ClientId))
        {
            throw new BusOperationException("应用id不能为空");
        }
        if (string.IsNullOrEmpty(request.EventCode))
        {
            throw new BusOperationException("发布消息代码不能为空");
        }
        if (string.IsNullOrEmpty(request.EventData))
        {
            throw new BusOperationException("发布消息内容不能为空");
        }
        var register = await _eventPublishService.GetRegisterByEventCodeAsync(request.EventCode);
        if (register == null)
        {
            throw new BusOperationException("未注册的事件代码，发布消息失败");
        }
        var needValidateSign = _eventbusOptions.ValidateSign;
        if (needValidateSign)
        {
            var application = await _db.Queryable<Applications>()
                .Where(x => x.ClientId == request.ClientId)
                .FirstAsync();
            if (application == null || application.Status != 1)
            {
                throw new BusOperationException("发布应用不存在或已禁用，无法验证签名");
            }
            if (string.IsNullOrWhiteSpace(request.Sign))
            {
                throw new BusOperationException("签名参数不能为空");
            }
            _eventPublishService.ValidatePublishSign(request.EventData, request.Sign, application.ClientSecret);
        }
        await _eventPublishService.PublishAsync(register, new EventPublishCommand
        {
            ClientId = request.ClientId,
            EventId = request.EventId,
            EventName = request.EventName,
            BizNo = request.BizNo,
            EventData = request.EventData,
        }, ct);
    }
}
