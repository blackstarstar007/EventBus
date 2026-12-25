using DotNetCore.EventBus.IServices;
using DotNetCore.EventBus.Dto;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Samples.DotNetCore.EventBus.Models;
using System.Diagnostics;

namespace Samples.DotNetCore.EventBus.Controllers
{
    public class HomeController : Controller
    {
        private readonly IHomeService _homeService;

        /// <summary>
        /// 构造函数
        /// </summary>
        public HomeController(IHomeService homeService)
        {
            _homeService = homeService;
        }

        /// <summary>
        /// 总览首页
        /// </summary>
        public async Task<IActionResult> Index()
        {
            var viewModel = await _homeService.GetOverviewAsync();
            return View(viewModel);
        }

        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
