using DotNetCore.EventBus.IServices;
using DotNetCore.EventBus.Dto;
using Microsoft.AspNetCore.Mvc;
using DotNetCore.EventBus.Infrastructure.Exceptions;

namespace DotNetCore.EventBus.Dashboard.Controllers
{
    /// <summary>
    /// 应用管理控制器
    /// </summary>
    [Route("[controller]")]
    public class ApplicationController : Controller
    {
        private readonly IApplicationService _applicationService;

        /// <summary>
        /// 构造函数
        /// </summary>
        public ApplicationController(IApplicationService applicationService)
        {
            _applicationService = applicationService;
        }

        /// <summary>
        /// 应用列表
        /// </summary>
        [HttpGet("Index")]
        public async Task<IActionResult> Index(ApplicationRequest request)
        {
            var page = await _applicationService.GetPageAsync(request);
            return View(new ApplicationPageResponse() { Page = page });
        }

        /// <summary>
        /// 新增应用
        /// </summary>
        [HttpGet("Create")]
        public IActionResult Create()
        {
            return View(new ApplicationCreateRequest() { Status = 1 });
        }

        /// <summary>
        /// 新增应用
        /// </summary>
        [HttpPost("Create")]
        public async Task<IActionResult> Create([FromForm] ApplicationCreateRequest request)
        {
            try
            {
                await _applicationService.CreateAsync(request, HttpContext.RequestAborted);
            }
            catch (BusinessException ex)
            {
                ViewData["Error"] = ex.Message;
                return View(request);
            }
            return Redirect("Index");
        }

        /// <summary>
        /// 编辑应用
        /// </summary>
        [HttpGet("Edit")]
        public async Task<IActionResult> Edit(long id)
        {
            var model = await _applicationService.GetEditAsync(id);
            if (model == null)
            {
                return Redirect("Index");
            }
            return View(model);
        }

        /// <summary>
        /// 编辑应用
        /// </summary>
        [HttpPost("Edit")]
        public async Task<IActionResult> Edit([FromForm] ApplicationEditRequest request)
        {
            try
            {
                var success = await _applicationService.EditAsync(request, HttpContext.RequestAborted);
                if (!success)
                {
                    return Redirect("Index");
                }
            }
            catch (BusinessException ex)
            {
                ViewData["Error"] = ex.Message;
                return View(request);
            }
            return Redirect("Index");
        }

        /// <summary>
        /// 查看应用
        /// </summary>
        [HttpGet("Detail")]
        public async Task<IActionResult> Detail(long id)
        {
            var model = await _applicationService.GetDetailAsync(id);
            if (model == null)
            {
                return Redirect("Index");
            }
            return View(model);
        }

        /// <summary>
        /// 删除应用
        /// </summary>
        [HttpPost("Delete")]
        public async Task<IActionResult> Delete(long id)
        {
            try
            {
                var success = await _applicationService.DeleteAsync(id, HttpContext.RequestAborted);
                if (!success)
                {
                    return Redirect("Index");
                }
            }
            catch (BusinessException ex)
            {
                TempData["Error"] = ex.Message;
            }
            return Redirect("Index");
        }
    }
}
