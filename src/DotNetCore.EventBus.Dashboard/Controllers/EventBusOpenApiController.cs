using DotNetCore.EventBus.IServices;
using DotNetCore.EventBus.Dto;
using DotNetCore.EventBus.Infrastructure.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DotNetCore.EventBus.Dashboard.Controllers
{
    /// <summary>
    /// 事件总线对外接口
    /// </summary>
    [AllowAnonymous]
    [Route("[controller]")]
    public class EventBusOpenApiController : Controller
    {
        private readonly IEventBusOpenApiService _eventBusOpenApiService;

        /// <summary>
        /// 构造函数
        /// </summary>
        public EventBusOpenApiController(IEventBusOpenApiService eventBusOpenApiService)
        {
            _eventBusOpenApiService = eventBusOpenApiService;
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
            await _eventBusOpenApiService.PublishAsync(request, HttpContext.RequestAborted);
            return result.SetSuccess(true);
        }
    }
}
