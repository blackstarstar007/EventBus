using DotNetCore.EventBus.IServices;
using DotNetCore.EventBus.Dto;
using DotNetCore.EventBus.Infrastructure.Filter;
using DotNetCore.EventBus.Infrastructure.Models;
using Microsoft.AspNetCore.Mvc;

namespace Samples.DotNetCore.EventBus.Controllers
{
    /// <summary>
    /// 订阅事件控制器
    /// </summary>
    [Route("[controller]")]
    public class EventSubscribeController : Controller
    {
        private readonly IEventSubscribeService _eventSubscribeService;

        /// <summary>
        /// 构造函数
        /// </summary>
        public EventSubscribeController(IEventSubscribeService eventSubscribeService)
        {
            _eventSubscribeService = eventSubscribeService;
        }

        /// <summary>
        /// 订阅事件-首页
        /// </summary>
        [HttpGet("Index")]
        public async Task<IActionResult> Index(GetSubscribeListRequest request)
        {
            var page = await _eventSubscribeService.GetPageAsync(request);
            return View(new EventbusSubscribeListPageResponse() { Page = page });
        }

        /// <summary>
        /// 订阅事件-新增
        /// </summary>
        [HttpGet("Create")]
        public async Task<IActionResult> Create()
        {
            await LoadGroupsAsync();
            await LoadApplicationsAsync();
            return View();
        }

        /// <summary>
        /// 根据事件分组获取可订阅的注册事件
        /// </summary>
        [HttpGet("GetRegisterEvents")]
        public async Task<IActionResult> GetRegisterEvents(string groupCode)
        {
            var list = await _eventSubscribeService.GetRegisterEventsAsync(groupCode);
            return Json(list);
        }

        /// <summary>
        /// 订阅事件-新增
        /// </summary>
        [HttpPost("Create")]
        public async Task<IActionResult> Create([FromForm] EventbusSubscribeListCreateRequest request)
        {
            await LoadGroupsAsync(request.GroupCode);
            await LoadApplicationsAsync(request.ClientId);
            try
            {
                await _eventSubscribeService.CreateAsync(request, HttpContext.RequestAborted);
            }
            catch (BusOperationException ex)
            {
                ViewData["Error"] = ex.Message;
                return View();
            }
            return Redirect("Index");
        }

        /// <summary>
        /// 订阅事件-编辑
        /// </summary>
        [HttpGet("Edit")]
        public async Task<IActionResult> Edit(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return Redirect("Index");
            }
            var model = await _eventSubscribeService.GetByIdAsync(id);
            if (model == null)
            {
                return Redirect("Index");
            }
            var register = await _eventSubscribeService.GetRegisterByEventAsync(model.EventCode, model.EventName);
            await LoadGroupsAsync(register?.GroupCode);
            await LoadApplicationsAsync(model.ClientId);
            ViewBag.SelectedEventCode = model.EventCode;
            ViewBag.SelectedEventName = model.EventName;
            return View(model);
        }

        /// <summary>
        /// 订阅事件-编辑
        /// </summary>
        [HttpPost("Edit")]
        public async Task<IActionResult> Edit([FromForm] EventbusSubscribeListEditRequest request)
        {
            if (string.IsNullOrEmpty(request.Id))
            {
                return Redirect("Index");
            }
            var model = await _eventSubscribeService.GetByIdAsync(request.Id);
            if (model == null)
            {
                return Redirect("Index");
            }
            try
            {
                await _eventSubscribeService.UpdateAsync(model, request, HttpContext.RequestAborted);
            }
            catch (BusOperationException ex)
            {
                return await EditErrorAsync(ex.Message, model, request);
            }
            return Redirect("Index");
        }

        /// <summary>
        /// 订阅事件-查看
        /// </summary>
        [HttpGet("Detail")]
        public async Task<IActionResult> Detail(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return Redirect("Index");
            }
            var model = await _eventSubscribeService.GetByIdAsync(id);
            if (model == null)
            {
                return Redirect("Index");
            }
            return View(model);
        }

        /// <summary>
        /// 订阅事件-删除
        /// </summary>
        [HttpPost("Delete")]
        public async Task<IActionResult> Delete(string id)
        {
            try
            {
                var success = await _eventSubscribeService.DeleteAsync(id, HttpContext.RequestAborted);
                if (!success)
                {
                    return Redirect("Index");
                }
            }
            catch (BusOperationException ex) when (ex.Message == "删除失败")
            {
                ViewData["Error"] = ex.Message;
                return View();
            }
            return Redirect("Index");
        }

        private async Task<IActionResult> EditErrorAsync(string error, EventbusSubscribeList model, EventbusSubscribeListEditRequest request)
        {
            await LoadGroupsAsync(request.GroupCode);
            await LoadApplicationsAsync(request.ClientId);
            ViewBag.SelectedEventCode = request.EventCode;
            ViewBag.SelectedEventName = request.EventName;
            ViewData["Error"] = error;
            return View(model);
        }

        private async Task LoadApplicationsAsync(string selectedClientId = "")
        {
            ViewBag.Applications = await _eventSubscribeService.GetApplicationsAsync();
            ViewBag.SelectedClientId = selectedClientId;
        }

        private async Task LoadGroupsAsync(string selectedGroupCode = "")
        {
            ViewBag.Groups = await _eventSubscribeService.GetGroupsAsync();
            ViewBag.SelectedGroupCode = selectedGroupCode;
        }
    }
}
