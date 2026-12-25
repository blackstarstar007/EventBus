using DotNetCore.EventBus.IServices;
using DotNetCore.EventBus.Dto;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using DotNetCore.EventBus.Dashboard.Models;
using Microsoft.AspNetCore.Diagnostics;
using System.Diagnostics;

namespace DotNetCore.EventBus.Dashboard.Controllers
{
    public class HomeController : Controller
    {
        private readonly IHomeService _homeService;
        private readonly ILogger<HomeController> _logger;

        /// <summary>
        /// 构造函数
        /// </summary>
        public HomeController(IHomeService homeService, ILogger<HomeController> logger)
        {
            _homeService = homeService;
            _logger = logger;
        }

        /// <summary>
        /// 总览首页
        /// </summary>
        public async Task<IActionResult> Index()
        {
            var viewModel = await _homeService.GetOverviewAsync();
            return View(viewModel);
        }

        /// <summary>
        /// 错误页面
        /// </summary>
        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            var requestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
            var statusCode = HttpContext.Response.StatusCode;
            if (statusCode < 400)
            {
                statusCode = StatusCodes.Status500InternalServerError;
            }

            var exceptionFeature = HttpContext.Features.Get<IExceptionHandlerPathFeature>();
            if (exceptionFeature?.Error != null)
            {
                _logger.LogError(exceptionFeature.Error, "请求处理异常，RequestId: {RequestId}", requestId);
            }

            return View(new ErrorViewModel
            {
                RequestId = requestId,
                StatusCode = statusCode
            });
        }
    }
}
