using DotNetCore.EventBus.Infrastructure.Dto;
using DotNetCore.EventBus.Infrastructure.Models;
using DotNetCore.EventBus.Infrastructure.ViewModel;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;

namespace Samples.DotNetCore.EventBus.Controllers
{
    /// <summary>
    /// 系统配置控制器
    /// </summary>
    [Route("[controller]")]
    public class EventbusConfigController : Controller
    {
        /*
        private static readonly string[] ProviderOptions = new[] { "Default", "Redis", "Kafka" };

        private readonly ISqlSugarClient _db;

        public EventbusConfigController(ISqlSugarClient db)
        {
            _db = db;
        }

        /// <summary>
        /// 配置列表
        /// </summary>
        [HttpGet("Index")]
        public async Task<IActionResult> Index(EventbusConfigRequest request)
        {
            RefAsync<int> total = new();
            var data = await _db.Queryable<EventbusConfig>()
                .WhereIF(!string.IsNullOrEmpty(request.Provider), x => x.Provider == request.Provider)
                .WhereIF(!string.IsNullOrEmpty(request.TopicPrefix), x => x.TopicPrefix.Contains(request.TopicPrefix))
                .Select(x => new EventbusConfigResponse()
                {
                    Id = x.Id,
                    Provider = x.Provider,
                    TopicPrefix = x.TopicPrefix,
                    RetryCount = x.RetryCount,
                    RetryInterval = x.RetryInterval,
                    RedisConfigJson = x.RedisConfigJson,
                    CreatedName = x.CreatedName,
                    CreatedTime = x.CreatedTime,
                    ModifiedName = x.ModifiedName,
                    ModifiedTime = x.ModifiedTime,
                })
                .OrderByDescending(x => x.Id)
                .ToPageListAsync(request.PageIndex, request.PageSize, total);
            var page = new PaginationViewModel<EventbusConfigResponse>(request.PageIndex, request.PageSize, data, total);
            return View(new EventbusConfigViewModel() { Page = page, Providers = ProviderOptions });
        }

        /// <summary>
        /// 新增配置
        /// </summary>
        [HttpGet("Create")]
        public IActionResult Create()
        {
            ViewBag.Providers = ProviderOptions;
            return View(new EventbusConfigCreateRequest());
        }

        /// <summary>
        /// 新增配置
        /// </summary>
        [HttpPost("Create")]
        public async Task<IActionResult> Create([FromForm] EventbusConfigCreateRequest request)
        {
            ViewBag.Providers = ProviderOptions;
            var provider = NormalizeProvider(request.Provider);
            if (provider == null)
            {
                ViewData["Error"] = "请选择有效的 Provider";
                return View(request);
            }
            if (string.IsNullOrWhiteSpace(request.TopicPrefix))
            {
                ViewData["Error"] = "前缀标识不能为空";
                return View(request);
            }
            if (request.RetryCount < 0)
            {
                ViewData["Error"] = "重试次数不能小于0";
                return View(request);
            }
            if (!IsRetryIntervalValid(request.RetryInterval))
            {
                ViewData["Error"] = "重试间隔格式不正确，请填写以英文逗号分隔的正整数，如：5,10,30";
                return View(request);
            }

            var model = new EventbusConfig()
            {
                Provider = provider,
                TopicPrefix = request.TopicPrefix.Trim(),
                RetryCount = request.RetryCount,
                RetryInterval = request.RetryInterval.Trim(),
                RedisConfigJson = request.RedisConfigJson,
                Remark = request.Remark,
                CreatedBy = "1",
                CreatedName = "1",
                CreatedTime = DateTime.Now,
            };
            var result = await _db.Insertable(model).ExecuteCommandAsync();
            if (result <= 0)
            {
                ViewData["Error"] = "创建失败";
                return View(request);
            }
            return Redirect("Index");
        }

        /// <summary>
        /// 编辑配置
        /// </summary>
        [HttpGet("Edit")]
        public async Task<IActionResult> Edit(int id)
        {
            var model = await _db.Queryable<EventbusConfig>()
                .Where(x => x.Id == id)
                .FirstAsync();
            if (model == null)
            {
                return Redirect("Index");
            }
            ViewBag.Providers = ProviderOptions;
            return View(new EventbusConfigEditRequest()
            {
                Id = model.Id,
                Provider = model.Provider,
                TopicPrefix = model.TopicPrefix,
                RetryCount = model.RetryCount,
                RetryInterval = model.RetryInterval,
                RedisConfigJson = model.RedisConfigJson,
                Remark = model.Remark,
            });
        }

        /// <summary>
        /// 编辑配置
        /// </summary>
        [HttpPost("Edit")]
        public async Task<IActionResult> Edit([FromForm] EventbusConfigEditRequest request)
        {
            ViewBag.Providers = ProviderOptions;
            var model = await _db.Queryable<EventbusConfig>()
                .Where(x => x.Id == request.Id)
                .FirstAsync();
            if (model == null)
            {
                return Redirect("Index");
            }

            var provider = NormalizeProvider(request.Provider);
            if (provider == null)
            {
                ViewData["Error"] = "请选择有效的 Provider";
                return View(request);
            }
            if (string.IsNullOrWhiteSpace(request.TopicPrefix))
            {
                ViewData["Error"] = "前缀标识不能为空";
                return View(request);
            }
            if (request.RetryCount < 0)
            {
                ViewData["Error"] = "重试次数不能小于0";
                return View(request);
            }
            if (!IsRetryIntervalValid(request.RetryInterval))
            {
                ViewData["Error"] = "重试间隔格式不正确，请填写以英文逗号分隔的正整数，如：5,10,30";
                return View(request);
            }

            model.Provider = provider;
            model.TopicPrefix = request.TopicPrefix.Trim();
            model.RetryCount = request.RetryCount;
            model.RetryInterval = request.RetryInterval.Trim();
            model.RedisConfigJson = request.RedisConfigJson;
            model.Remark = request.Remark;
            model.ModifiedBy = "1";
            model.ModifiedName = "1";
            model.ModifiedTime = DateTime.Now;
            var result = await _db.Updateable(model).ExecuteCommandAsync();
            if (result <= 0)
            {
                ViewData["Error"] = "保存失败";
                return View(request);
            }
            return Redirect("Index");
        }

        /// <summary>
        /// 查看配置
        /// </summary>
        [HttpGet("Detail")]
        public async Task<IActionResult> Detail(int id)
        {
            var model = await _db.Queryable<EventbusConfig>()
                .Where(x => x.Id == id)
                .FirstAsync();
            if (model == null)
            {
                return Redirect("Index");
            }
            return View(model);
        }

        /// <summary>
        /// 删除配置
        /// </summary>
        [HttpPost("Delete")]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _db.Deleteable<EventbusConfig>()
                .Where(x => x.Id == id)
                .ExecuteCommandAsync();
            if (result <= 0)
            {
                TempData["Error"] = "删除失败";
            }
            return Redirect("Index");
        }

        private static string NormalizeProvider(string provider)
        {
            return string.IsNullOrWhiteSpace(provider)
                ? null
                : ProviderOptions.FirstOrDefault(x => x.Equals(provider.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        private static bool IsRetryIntervalValid(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }
            var parts = value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            return parts.Length > 0 && parts.All(x => int.TryParse(x, out var seconds) && seconds > 0);
        }
        */
    }
}
