using DotNetCore.EventBus.IServices;
using DotNetCore.EventBus.Dto;
using DotNetCore.EventBus.Infrastructure.Filter;
using DotNetCore.EventBus.Infrastructure.Models;
using Microsoft.AspNetCore.Mvc;

namespace Samples.DotNetCore.EventBus.Controllers
{
    /// <summary>
    /// 事件组控制器
    /// </summary>
    [Route("[controller]")]
    public class EventGroupController : Controller
    {
        private readonly IEventGroupService _eventGroupService;

        /// <summary>
        /// 构造函数
        /// </summary>
        public EventGroupController(IEventGroupService eventGroupService)
        {
            _eventGroupService = eventGroupService;
        }

        /// <summary>
        /// 事件分组-首页
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        [HttpGet("Index")]
        public async Task<IActionResult> Index(EventbusGroupRequest request)
        {
            var page = await _eventGroupService.GetPageAsync(request);
            return View(new EventbusGroupPageResponse() { Page = page });
        }

        /// <summary>
        /// 事件分组-启动消费
        /// </summary>
        [HttpPost("Start")]
        public async Task<IActionResult> Start(string id)
        {
            try
            {
                var message = await _eventGroupService.StartAsync(id, HttpContext.RequestAborted);
                TempData["Success"] = message;
            }
            catch (BusOperationException ex)
            {
                TempData["Error"] = ex.Message;
            }
            return Redirect("Index");
        }

        /// <summary>
        /// 事件分组-停止消费
        /// </summary>
        [HttpPost("Stop")]
        public async Task<IActionResult> Stop(string id)
        {
            try
            {
                var message = await _eventGroupService.StopAsync(id, HttpContext.RequestAborted);
                TempData["Success"] = message;
            }
            catch (BusOperationException ex)
            {
                TempData["Error"] = ex.Message;
            }
            return Redirect("Index");
        }

        /// <summary>
        /// 事件分组-运行日志
        /// </summary>
        [HttpGet("Logs")]
        public async Task<IActionResult> Logs(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return Redirect("Index");
            }
            var viewModel = await _eventGroupService.GetLogsViewModelAsync(id);
            if (viewModel == null)
            {
                return Redirect("Index");
            }
            return View(viewModel);
        }

        /// <summary>
        /// 事件分组-运行日志（轮询接口）
        /// </summary>
        [HttpGet("GetLogs")]
        public async Task<IActionResult> GetLogs(string groupCode, int take = 200)
        {
            var (isRunning, logs) = await _eventGroupService.GetLogsAsync(groupCode, take);
            return Json(new
            {
                success = true,
                isRunning,
                logs,
            });
        }

        /// <summary>
        /// 事件分组-新增
        /// </summary>
        /// <returns></returns>
        [HttpGet("Create")]
        public IActionResult Create()
        {
            return View();
        }

        /// <summary>
        /// 事件分组-新增
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        [HttpPost("Create")]
        public async Task<IActionResult> Create([FromForm] EventbusGroupCreateRequest request)
        {
            try
            {
                await _eventGroupService.CreateAsync(request, HttpContext.RequestAborted);
            }
            catch (BusOperationException ex)
            {
                ViewData["Error"] = ex.Message;
                return View();
            }
            return Redirect("Index");
        }

        /// <summary>
        /// 事件分组-编辑
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpGet("Edit")]
        public async Task<IActionResult> Edit(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return Redirect("Index");
            }
            try
            {
                var model = await _eventGroupService.GetEditableAsync(id);
                if (model == null)
                {
                    return Redirect("Index");
                }
                return View(model);
            }
            catch (BusOperationException ex)
            {
                TempData["Error"] = ex.Message;
                return Redirect("Index");
            }
        }

        /// <summary>
        /// 事件分组-编辑
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        [HttpPost("Edit")]
        public async Task<IActionResult> Edit([FromForm] EventbusGroupEditRequest request)
        {
            if (string.IsNullOrEmpty(request.Id))
            {
                return Redirect("Index");
            }
            EventbusGroup model;
            try
            {
                model = await _eventGroupService.GetEditableAsync(request.Id);
            }
            catch (BusOperationException ex)
            {
                TempData["Error"] = ex.Message;
                return Redirect("Index");
            }
            if (model == null)
            {
                return Redirect("Index");
            }
            try
            {
                await _eventGroupService.UpdateAsync(model, request, HttpContext.RequestAborted);
            }
            catch (BusOperationException ex)
            {
                ViewData["Error"] = ex.Message;
                return View(model);
            }
            return Redirect("Index");
        }

        /// <summary>
        /// 事件分组-查看
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpGet("Detail")]
        public async Task<IActionResult> Detail(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return Redirect("Index");
            }
            var model = await _eventGroupService.GetByIdAsync(id);
            if (model == null)
            {
                return Redirect("Index");
            }
            return View(model);
        }

        /// <summary>
        /// 事件分组-删除
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpPost("Delete")]
        public async Task<IActionResult> Delete(string id)
        {
            try
            {
                await _eventGroupService.DeleteAsync(id, HttpContext.RequestAborted);
                return Redirect("Index");
            }
            catch (BusOperationException ex) when (ex.Message == "删除失败")
            {
                ViewData["Error"] = ex.Message;
                return View();
            }
            catch (BusOperationException ex)
            {
                TempData["Error"] = ex.Message;
                return Redirect("Index");
            }
        }
    }
}
