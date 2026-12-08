using DotNetCore.EventBus.Infrastructure.Options;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Samples.DotNetCore.EventBus.Options;
using Samples.DotNetCore.EventBus.ViewModels;

namespace Samples.DotNetCore.EventBus.Controllers
{
    /// <summary>
    /// 系统配置：仅展示 appsettings 中的 EventBus 配置，不读写数据库
    /// </summary>
    [Route("[controller]")]
    public class SystemConfigController : Controller
    {
        private readonly EventbusOptions _eventbusOptions;
        private readonly AuthOptions _authOptions;

        public SystemConfigController(IOptions<EventbusOptions> eventbusOptions, IOptions<AuthOptions> authOptions)
        {
            _eventbusOptions = eventbusOptions.Value;
            _authOptions = authOptions.Value;
        }

        /// <summary>
        /// 默认展示系统配置
        /// </summary>
        [HttpGet("")]
        [HttpGet("Index")]
        public IActionResult Index()
        {
            var model = new SystemConfigViewModel
            {
                Provider = _eventbusOptions.Provider,
                Prefix = _eventbusOptions.Prefix,
                RetryIntervals = _eventbusOptions.RetryIntervals,
                ValidateSign = _eventbusOptions.ValidateSign,
                Username = _authOptions.Username,
                Password = _authOptions.Password,
                DisplayName = _authOptions.DisplayName,
            };
            return View(model);
        }
    }
}
