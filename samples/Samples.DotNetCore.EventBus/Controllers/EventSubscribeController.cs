using DotNetCore.EventBus.Infrastructure.Constant;
using DotNetCore.EventBus.Infrastructure.Dto;
using DotNetCore.EventBus.Infrastructure.IdGenerate;
using DotNetCore.EventBus.Infrastructure.Models;
using DotNetCore.EventBus.Infrastructure.Paged;
using DotNetCore.EventBus.Infrastructure.Redis;
using DotNetCore.EventBus.Infrastructure.ViewModel;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;

namespace Samples.DotNetCore.EventBus.Controllers
{
    /// <summary>
    /// 订阅事件控制器
    /// </summary>
    [Route("[controller]")]
    public class EventSubscribeController : Controller
    {
        private readonly ILogger<EventSubscribeController> _logger;
        private readonly ISqlSugarClient _db;
        private readonly IRedisService _redisService;

        public EventSubscribeController(ILogger<EventSubscribeController> logger,
            ISqlSugarClient db,
            IRedisService redisService)
        {
            _logger = logger;
            _db = db;
            _redisService = redisService;
        }

        /// <summary>
        /// 订阅事件-首页
        /// </summary>
        [HttpGet("Index")]
        public async Task<IActionResult> Index(GetSubscribeListRequest request)
        {
            RefAsync<int> total = new();
            var data = await _db.Queryable<SubscribeEventList>()
                .WhereIF(!string.IsNullOrEmpty(request.EventCode), x => x.EventCode == request.EventCode)
                .WhereIF(!string.IsNullOrEmpty(request.EventName), x => x.EventName == request.EventName)
                .WhereIF(!string.IsNullOrEmpty(request.ClientId), x => x.ClientId == request.ClientId)
                .Select(x => new QuerySubscribeEventListResponse()
                {
                    Id = x.Id,
                    EventCode = x.EventCode,
                    EventName = x.EventName,
                    ClientId = x.ClientId,
                    ClientType = x.ClientType,
                    AuthType = x.AuthType,
                    ApiTimeout = x.ApiTimeout,
                    TokenUrl = x.TokenUrl,
                    ApiUrl = x.ApiUrl,
                    TokenCacheDuration = x.TokenCacheDuration,
                    IsValidToken = x.IsValidToken,
                    Remark = x.Remark,
                    CreatedBy = x.CreatedBy,
                    CreatedName = x.CreatedName,
                    CreatedTime = x.CreatedTime,
                    Extend = x.Extend,
                })
                .OrderByDescending(x => x.CreatedTime)
                .ToPageListAsync(request.PageIndex, request.PageSize, total);
            var page = new PaginationViewModel<QuerySubscribeEventListResponse>(request.PageIndex, request.PageSize, data, total);
            return View(new SubscribeEventListViewModel() { Page = page });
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
            if (string.IsNullOrEmpty(groupCode))
            {
                return Json(new List<QueryRegisterEventListResponse>());
            }
            var list = await _db.Queryable<RegisterEventList>()
                .Where(x => x.GroupCode == groupCode)
                .OrderBy(x => x.EventName)
                .Select(x => new QueryRegisterEventListResponse()
                {
                    Id = x.Id,
                    EventCode = x.EventCode,
                    EventName = x.EventName,
                    GroupCode = x.GroupCode,
                    GroupName = x.GroupName,
                    EventParams = x.EventParams,
                })
                .ToListAsync();
            return Json(list);
        }

        /// <summary>
        /// 订阅事件-新增
        /// </summary>
        [HttpPost("Create")]
        public async Task<IActionResult> Create([FromForm] SubscribeEventListCreateRequest request)
        {
            await LoadGroupsAsync(request.GroupCode);
            await LoadApplicationsAsync(request.ClientId);
            var isValidToken = request.IsValidToken ?? true;
            if (string.IsNullOrEmpty(request.GroupCode))
            {
                ViewData["Error"] = "请选择事件分组";
                return View();
            }
            if (string.IsNullOrEmpty(request.EventCode) || string.IsNullOrEmpty(request.EventName))
            {
                ViewData["Error"] = "请选择要订阅的事件";
                return View();
            }
            var register = await _db.Queryable<RegisterEventList>()
                .Where(x => x.GroupCode == request.GroupCode && x.EventCode == request.EventCode && x.EventName == request.EventName)
                .FirstAsync();
            if (register == null)
            {
                ViewData["Error"] = "所选事件不存在，请重新选择";
                return View();
            }
            if (string.IsNullOrEmpty(request.ClientId))
            {
                ViewData["Error"] = "请选择订阅应用";
                return View();
            }
            var application = await _db.Queryable<Applications>()
                .Where(x => x.ClientId == request.ClientId)
                .FirstAsync();
            if (application == null)
            {
                ViewData["Error"] = "所选订阅应用不存在";
                return View();
            }
            if (string.IsNullOrEmpty(request.ApiUrl))
            {
                ViewData["Error"] = "回调api地址不能为空";
                return View();
            }
            if (isValidToken && string.IsNullOrEmpty(request.TokenUrl))
            {
                ViewData["Error"] = "获取token地址不能为空";
                return View();
            }
            var isExists = await _db.Queryable<SubscribeEventList>()
                .Where(x => x.ClientId == request.ClientId && x.EventName == request.EventName)
                .AnyAsync();
            if (isExists)
            {
                ViewData["Error"] = "请勿重复订阅";
                return View();
            }

            var model = new SubscribeEventList
            {
                Id = IdGenerateExtension.NewSequentialGuid(),
                EventCode = register.EventCode,
                EventName = register.EventName,
                ClientType = request.ClientType ?? 1,
                ClientId = request.ClientId,
                AuthType = request.AuthType ?? 0,
                TokenUrl = request.TokenUrl?.Trim(),
                ApiUrl = request.ApiUrl?.Trim(),
                TokenCacheDuration = request.TokenCacheDuration ?? 86400M,
                ApiTimeout = request.ApiTimeout ?? 3000,
                IsValidToken = isValidToken,
                Remark = request.Remark,
                CreatedBy = "1",
                CreatedName = "1",
                CreatedTime = DateTime.Now,
            };
            var result = await _db.Insertable<SubscribeEventList>(model).ExecuteCommandAsync();
            if (result <= 0)
            {
                ViewData["Error"] = "订阅失败";
                return View();
            }
            await RemoveCacheAsync(request.EventName);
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
            var model = await _db.Queryable<SubscribeEventList>()
                .Where(x => x.Id == id)
                .FirstAsync();
            if (model == null)
            {
                return Redirect("Index");
            }
            var register = await _db.Queryable<RegisterEventList>()
                .Where(x => x.EventCode == model.EventCode && x.EventName == model.EventName)
                .FirstAsync();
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
        public async Task<IActionResult> Edit([FromForm] SubscribeEventListEditRequest request)
        {
            if (string.IsNullOrEmpty(request.Id))
            {
                return Redirect("Index");
            }
            var model = await _db.Queryable<SubscribeEventList>()
                .Where(x => x.Id == request.Id)
                .FirstAsync();
            if (model == null)
            {
                return Redirect("Index");
            }
            var isValidToken = request.IsValidToken ?? true;
            if (string.IsNullOrEmpty(request.GroupCode))
            {
                return await EditErrorAsync("请选择事件分组", model, request);
            }
            if (string.IsNullOrEmpty(request.EventCode) || string.IsNullOrEmpty(request.EventName))
            {
                return await EditErrorAsync("请选择要订阅的事件", model, request);
            }
            var register = await _db.Queryable<RegisterEventList>()
                .Where(x => x.GroupCode == request.GroupCode && x.EventCode == request.EventCode && x.EventName == request.EventName)
                .FirstAsync();
            if (register == null)
            {
                return await EditErrorAsync("所选事件不存在，请重新选择", model, request);
            }
            if (string.IsNullOrEmpty(request.ClientId))
            {
                return await EditErrorAsync("请选择订阅应用", model, request);
            }
            var application = await _db.Queryable<Applications>()
                .Where(x => x.ClientId == request.ClientId)
                .FirstAsync();
            if (application == null)
            {
                return await EditErrorAsync("所选订阅应用不存在", model, request);
            }
            if (string.IsNullOrEmpty(request.ApiUrl))
            {
                return await EditErrorAsync("回调api地址不能为空", model, request);
            }
            if (isValidToken && string.IsNullOrEmpty(request.TokenUrl))
            {
                return await EditErrorAsync("获取token地址不能为空", model, request);
            }
            var isExists = await _db.Queryable<SubscribeEventList>()
                .Where(x => x.ClientId == request.ClientId && x.EventName == request.EventName && x.Id != request.Id)
                .AnyAsync();
            if (isExists)
            {
                return await EditErrorAsync("请勿重复订阅", model, request);
            }

            var oldEventName = model.EventName;
            model.EventCode = register.EventCode;
            model.EventName = register.EventName;
            model.ClientType = request.ClientType ?? 1;
            model.ClientId = request.ClientId;
            model.AuthType = request.AuthType ?? 0;
            model.TokenUrl = request.TokenUrl?.Trim();
            model.ApiUrl = request.ApiUrl?.Trim();
            model.TokenCacheDuration = request.TokenCacheDuration ?? 86400M;
            model.ApiTimeout = request.ApiTimeout ?? 3000;
            model.IsValidToken = isValidToken;
            model.Remark = request.Remark;
            model.ModifiedBy = "1";
            model.ModifiedName = "1";
            model.ModifiedTime = DateTime.Now;
            var result = await _db.Updateable(model).ExecuteCommandAsync();
            if (result <= 0)
            {
                return await EditErrorAsync("保存失败", model, request);
            }
            await RemoveCacheAsync(oldEventName, request.EventName);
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
            var model = await _db.Queryable<SubscribeEventList>()
                .Where(x => x.Id == id)
                .FirstAsync();
            if (model == null)
            {
                return Redirect("Index");
            }
            var application = await _db.Queryable<Applications>()
                .Where(x => x.ClientId == model.ClientId)
                .FirstAsync();
            ViewBag.ApplicationName = application?.AppName;
            return View(model);
        }

        /// <summary>
        /// 订阅事件-删除
        /// </summary>
        [HttpPost("Delete")]
        public async Task<IActionResult> Delete(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return Redirect("Index");
            }
            var model = await _db.Queryable<SubscribeEventList>()
                .Where(x => x.Id == id)
                .FirstAsync();
            if (model == null)
            {
                return Redirect("Index");
            }
            var result = await _db.Deleteable<SubscribeEventList>().Where(x => x.Id == id).ExecuteCommandAsync();
            if (result <= 0)
            {
                ViewData["Error"] = "删除失败";
                return View();
            }
            await RemoveCacheAsync(model.EventName);
            return Redirect("Index");
        }

        private async Task<IActionResult> EditErrorAsync(string error, SubscribeEventList model, SubscribeEventListEditRequest request)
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
            ViewBag.Applications = await _db.Queryable<Applications>()
                .OrderBy(x => x.AppName)
                .ToListAsync();
            ViewBag.SelectedClientId = selectedClientId;
        }

        private async Task LoadGroupsAsync(string selectedGroupCode = "")
        {
            ViewBag.Groups = await _db.Queryable<EventGroup>()
                .OrderBy(x => x.Sort)
                .ToListAsync();
            ViewBag.SelectedGroupCode = selectedGroupCode;
        }

        private async Task RemoveCacheAsync(params string[] eventNames)
        {
            var keys = eventNames
                .Where(x => !string.IsNullOrEmpty(x))
                .Distinct()
                .SelectMany(eventName => new[]
                {
                    $"{CacheKeyConstant.Prefix}:EventBus:{eventName}",
                    $"{CacheKeyConstant.Prefix}:EventBus:SubscribeEventList_{eventName}"
                })
                .ToArray();
            await _redisService.RemoveAsync(keys);
        }
    }
}
