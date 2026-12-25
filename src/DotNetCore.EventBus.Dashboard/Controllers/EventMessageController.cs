using DotNetCore.EventBus.IServices;
using DotNetCore.EventBus.Dto;
using Microsoft.AspNetCore.Mvc;
using DotNetCore.EventBus.Infrastructure.Exceptions;

namespace DotNetCore.EventBus.Dashboard.Controllers
{
    /// <summary>
    /// 事件消息控制器
    /// </summary>
    [Route("[controller]")]
    public class EventMessageController : Controller
    {
        private readonly IEventMessageService _eventMessageService;

        /// <summary>
        /// 构造函数
        /// </summary>
        public EventMessageController(IEventMessageService eventMessageService)
        {
            _eventMessageService = eventMessageService;
        }

        /// <summary>
        /// 发布消息列表
        /// </summary>
        [HttpGet("Index")]
        public async Task<IActionResult> Index(GetEventbusPublishMessageRecordRequest request)
        {
            var page = await _eventMessageService.GetPageAsync(request);
            return View(new EventMessageListPageResponse() { Page = page });
        }

        /// <summary>
        /// 查看消息事件数据
        /// </summary>
        [HttpGet("GetEventData")]
        public async Task<IActionResult> GetEventData(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return Json(new { success = false, message = "缺少消息id" });
            }
            var (found, eventData) = await _eventMessageService.GetEventDataAsync(id);
            if (!found)
            {
                return Json(new { success = false, message = "消息不存在" });
            }
            return Json(new { success = true, eventData });
        }

        /// <summary>
        /// 发布消息详情及分页查看订阅执行记录
        /// </summary>
        [HttpGet("Detail")]
        public async Task<IActionResult> Detail(string id, int pageIndex = 1)
        {
            if (string.IsNullOrEmpty(id))
            {
                return Redirect("Index");
            }
            var viewModel = await _eventMessageService.GetDetailAsync(id, pageIndex);
            if (viewModel == null)
            {
                return Redirect("Index");
            }
            return View(viewModel);
        }

        /// <summary>
        /// 订阅应用执行记录列表
        /// </summary>
        [HttpGet("SubscribeRecords")]
        public async Task<IActionResult> SubscribeRecords(GetEventbusSubscribeMessageRecordRequest request)
        {
            var page = await _eventMessageService.GetSubscribeRecordsAsync(request);
            return View(page);
        }

        /// <summary>
        /// 查看订阅应用执行记录的请求接口详情
        /// </summary>
        [HttpGet("GetSubscribeRecordDetail")]
        public async Task<IActionResult> GetSubscribeRecordDetail(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return Json(new { success = false, message = "缺少记录id" });
            }
            var record = await _eventMessageService.GetSubscribeRecordDetailAsync(id);
            if (record == null)
            {
                return Json(new { success = false, message = "执行记录不存在" });
            }
            return Json(new
            {
                success = true,
                eventName = record.EventName,
                eventCode = record.EventCode,
                eventId = record.EventId,
                subscribeClientId = record.SubscribeClientId,
                requestUrl = record.RequestUrl,
                requestContent = record.RequestContent,
                responseStatus = record.ResponseStatus,
                responseContent = record.ResponseContent,
                remark = record.Remark,
                status = record.Status,
            });
        }

        /// <summary>
        /// 重试发布消息：重新推送到消息队列并重置处理状态
        /// </summary>
        [HttpPost("Retry")]
        public async Task<IActionResult> Retry(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return Redirect("Index");
            }
            var success = await _eventMessageService.RetryAsync(id, HttpContext.RequestAborted);
            if (!success)
            {
                return Redirect("Index");
            }
            TempData["Success"] = "已重新推送消息，等待订阅应用处理";
            return Redirect("Index");
        }

        /// <summary>
        /// 批量重试：将勾选的消息重新推送到消息队列
        /// </summary>
        [HttpPost("BatchRetry")]
        public async Task<IActionResult> BatchRetry([FromForm] List<string> ids)
        {
            try
            {
                var (successCount, totalCount) = await _eventMessageService.BatchRetryAsync(ids, HttpContext.RequestAborted);
                TempData[successCount == totalCount ? "Success" : "Error"] =
                    $"批量重试完成，成功 {successCount} 条，失败 {totalCount - successCount} 条";
            }
            catch (BusinessException ex)
            {
                TempData["Error"] = ex.Message;
            }
            return Redirect("Index");
        }
    }
}
