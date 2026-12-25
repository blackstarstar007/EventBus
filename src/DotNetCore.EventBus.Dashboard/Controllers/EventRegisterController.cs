using DotNetCore.EventBus.IServices;
using DotNetCore.EventBus.Dto;
using DotNetCore.EventBus.Infrastructure.Models;
using DotNetCore.EventBus.Infrastructure.Results;
using Microsoft.AspNetCore.Mvc;
using DotNetCore.EventBus.Infrastructure.Exceptions;

namespace DotNetCore.EventBus.Dashboard.Controllers
{
    /// <summary>
    /// 注册事件控制器
    /// </summary>
    [Route("[controller]")]
    public class EventRegisterController : Controller
    {
        private readonly IEventRegisterService _eventRegisterService;

        /// <summary>
        /// 构造函数
        /// </summary>
        public EventRegisterController(IEventRegisterService eventRegisterService)
        {
            _eventRegisterService = eventRegisterService;
        }

        /// <summary>
        /// 注册事件-首页
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        [HttpGet("Index")]
        public async Task<IActionResult> Index(GetEventbusRegisterListRequest request)
        {
            var page = await _eventRegisterService.GetPageAsync(request);
            ViewBag.Groups = await _eventRegisterService.GetGroupsAsync();
            return View(new EventbusRegisterListPageResponse() { Page = page });
        }

        /// <summary>
        /// 注册事件-发布消息
        /// </summary>
        [HttpGet("Publish")]
        public async Task<IActionResult> Publish(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return Redirect("Index");
            }
            var viewModel = await _eventRegisterService.GetPublishViewModelAsync(id);
            if (viewModel == null)
            {
                TempData["Error"] = "注册事件不存在，无法发布消息";
                return Redirect("Index");
            }
            return View(viewModel);
        }

        /// <summary>
        /// 注册事件-发布消息
        /// </summary>
        [HttpPost("Publish")]
        public async Task<IActionResult> Publish([FromForm] EventbusRegisterPublishRequest request)
        {
            if (string.IsNullOrEmpty(request.RegisterId))
            {
                return Redirect("Index");
            }
            var register = await _eventRegisterService.GetByIdAsync(request.RegisterId);
            if (register == null)
            {
                TempData["Error"] = "注册事件不存在，无法发布消息";
                return Redirect("Index");
            }
            try
            {
                await _eventRegisterService.PublishAsync(register, request, HttpContext.RequestAborted);
            }
            catch (BusinessException ex)
            {
                return await PublishErrorAsync(ex.Message, register, request);
            }
            TempData["Success"] = $"事件【{register.EventName}】消息已发布";
            return RedirectToAction("Index", "EventMessage");
        }

        /// <summary>
        /// 注册事件-模拟发布消息（批量生成事件ID与业务编号，默认发布100条）
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        [HttpPost("SimulatePublishAsync")]
        public async Task<ResultMessage<EventbusRegisterSimulatePublishResponse>> SimulatePublishAsync([FromBody] EventbusRegisterSimulatePublishRequest request)
        {
            return await _eventRegisterService.SimulatePublishAsync(request, HttpContext.RequestAborted);
        }

        private async Task<IActionResult> PublishErrorAsync(string error, EventbusRegisterList register, EventbusRegisterPublishRequest request)
        {
            var applications = await _eventRegisterService.GetApplicationsAsync();
            ViewData["Error"] = error;
            return View(new EventbusRegisterPublishResponse
            {
                Register = register,
                Applications = applications,
                Request = request,
            });
        }

        /// <summary>
        /// 注册事件-获取参数签名（展示签名参数拼接过程）
        /// </summary>
        [HttpPost("GetSign")]
        public async Task<IActionResult> GetSign(string id, string parameters, string secret)
        {
            try
            {
                var sign = await _eventRegisterService.GetSignAsync(id, parameters, secret);
                return Json(new
                {
                    success = true,
                    eventName = sign.EventName,
                    eventCode = sign.EventCode,
                    raw = sign.Raw,
                    parameters = sign.Parameters,
                    concat = sign.Concat,
                    secret = sign.Secret,
                    signData = sign.SignData,
                    sign = sign.Sign,
                });
            }
            catch (BusinessException ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// 计算发布消息签名（根据发布应用 ClientSecret 与事件数据自动生成）
        /// </summary>
        [HttpPost("GetPublishSign")]
        public async Task<IActionResult> GetPublishSign(string clientId, string eventData)
        {
            try
            {
                var sign = await _eventRegisterService.GetPublishSignAsync(clientId, eventData);
                return Json(new { success = true, sign });
            }
            catch (BusinessException ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// 注册事件-新增
        /// </summary>
        /// <returns></returns>
        [HttpGet("Create")]
        public async Task<IActionResult> Create()
        {
            ViewBag.Groups = await _eventRegisterService.GetGroupsAsync();
            return View();
        }

        /// <summary>
        /// 注册事件-新增
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        [HttpPost("Create")]
        public async Task<IActionResult> Create([FromForm] EventbusRegisterListCreateRequest request)
        {
            try
            {
                await _eventRegisterService.CreateAsync(request, HttpContext.RequestAborted);
            }
            catch (BusinessException ex)
            {
                ViewData["Error"] = ex.Message;
                return await Create();
            }
            return Redirect("Index");
        }

        /// <summary>
        /// 注册事件-编辑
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
            var model = await _eventRegisterService.GetByIdAsync(id);
            if (model == null)
            {
                return Redirect("Index");
            }
            ViewBag.Groups = await _eventRegisterService.GetGroupsAsync();
            return View(model);
        }

        /// <summary>
        /// 注册事件-编辑
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        [HttpPost("Edit")]
        public async Task<IActionResult> Edit([FromForm] EventbusRegisterListEditRequest request)
        {
            if (string.IsNullOrEmpty(request.Id))
            {
                return Redirect("Index");
            }
            var model = await _eventRegisterService.GetByIdAsync(request.Id);
            if (model == null)
            {
                return Redirect("Index");
            }
            ViewBag.Groups = await _eventRegisterService.GetGroupsAsync();
            try
            {
                await _eventRegisterService.UpdateAsync(model, request, HttpContext.RequestAborted);
            }
            catch (BusinessException ex)
            {
                ViewData["Error"] = ex.Message;
                return View(model);
            }
            return Redirect("Index");
        }

        /// <summary>
        /// 注册事件-查看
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
            var model = await _eventRegisterService.GetByIdAsync(id);
            if (model == null)
            {
                return Redirect("Index");
            }
            return View(model);
        }

        /// <summary>
        /// 注册事件-删除
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpPost("Delete")]
        public async Task<IActionResult> Delete(string id)
        {
            try
            {
                await _eventRegisterService.DeleteAsync(id, HttpContext.RequestAborted);
                return Redirect("Index");
            }
            catch (BusinessException ex) when (ex.Message == "删除失败")
            {
                ViewData["Error"] = ex.Message;
                return View();
            }
        }
    }
}
