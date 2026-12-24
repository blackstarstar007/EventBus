using DotNetCore.EventBus.Infrastructure.Abstractions;
using DotNetCore.EventBus.Infrastructure.Dto;
using DotNetCore.EventBus.Infrastructure.Filter;
using DotNetCore.EventBus.Infrastructure.Models;
using DotNetCore.EventBus.Infrastructure.Options;
using DotNetCore.EventBus.Infrastructure.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using SqlSugar;

namespace Samples.DotNetCore.EventBus.Controllers
{
    /// <summary>
    /// 事件总线对外接口
    /// </summary>
    [AllowAnonymous]
    [Route("[controller]")]
    public class EventBusOpenApiController : Controller
    {
        private readonly ILogger<EventBusOpenApiController> _logger;
        private readonly ISqlSugarClient _db;
        private readonly EventbusOptions _eventbusOptions;
        private readonly IEventPublishService _eventPublishService;

        public EventBusOpenApiController(ILogger<EventBusOpenApiController> logger,
            ISqlSugarClient db,
            IOptions<EventbusOptions> eventbusOptions,
            IEventPublishService eventPublishService)
        {
            _logger = logger;
            _db = db;
            _eventbusOptions = eventbusOptions.Value;
            _eventPublishService = eventPublishService;
        }

        /// <summary>
        /// 发布事件消息
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        [HttpPost("PublishAsync")]
        public async Task<ResultMessage<bool>> PublishAsync([FromBody] EventBusPublishRequest request)
        {
            var result = new ResultMessage<bool>();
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
            var needValidateSign = _eventbusOptions.ValidateSign; // || !string.IsNullOrWhiteSpace(request.Sign);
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
            }, HttpContext.RequestAborted);
            return result.SetSuccess(true);
        }
    }
}
