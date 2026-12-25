using System.Text.Encodings.Web;
using System.Text.Json;
using DotNetCore.EventBus.Infrastructure.Abstractions;
using DotNetCore.EventBus.Infrastructure.Dto;
using DotNetCore.EventBus.Infrastructure.Encrypt;
using DotNetCore.EventBus.Infrastructure.Filter;
using DotNetCore.EventBus.Infrastructure.IdGenerate;
using DotNetCore.EventBus.Infrastructure.Models;
using DotNetCore.EventBus.Infrastructure.Models.Enums;
using DotNetCore.EventBus.Infrastructure.Options;
using DotNetCore.EventBus.Infrastructure.Paged;
using DotNetCore.EventBus.Infrastructure.Results;
using DotNetCore.EventBus.Infrastructure.ViewModel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using SqlSugar;

namespace Samples.DotNetCore.EventBus.Controllers
{
    /// <summary>
    /// 注册事件控制器
    /// </summary>
    [Route("[controller]")]
    public class EventRegisterController : Controller
    {
        private readonly ILogger<EventRegisterController> _logger;
        private readonly ISqlSugarClient _db;
        private readonly IEventPublishService _eventPublishService;

        public EventRegisterController(ILogger<EventRegisterController> logger,
            ISqlSugarClient db,
            IEventPublishService eventPublishService)
        {
            _logger = logger;
            _db = db;
            _eventPublishService = eventPublishService;
        }

        /// <summary>
        /// 注册事件-首页
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        [HttpGet("Index")]
        public async Task<IActionResult> Index(GetEventbusRegisterListRequest request)
        {
            RefAsync<int> total = new();
            var data = await _db.Queryable<EventbusRegisterList>()
                .WhereIF(!string.IsNullOrEmpty(request.EventCode), x => x.EventCode == request.EventCode)
                .WhereIF(!string.IsNullOrEmpty(request.EventName), x => x.EventName == request.EventName)
                .WhereIF(!string.IsNullOrEmpty(request.GroupCode), x => x.GroupCode == request.GroupCode)
                .Select(x => new QueryEventbusRegisterListResponse()
                {
                    Id = x.Id,
                    EventCode = x.EventCode,
                    EventName = x.EventName,
                    EventParams = x.EventParams,
                    GroupCode = x.GroupCode,
                    GroupName = x.GroupName,
                    CreatedTime = x.CreatedTime,
                    Extend = x.Extend,
                })
                .OrderByDescending(x => x.CreatedTime)
                .ToPageListAsync(request.PageIndex, request.PageSize, total);
            var page = new PaginationViewModel<QueryEventbusRegisterListResponse>(request.PageIndex, request.PageSize, data, total);
            ViewBag.Groups = await _db.Queryable<EventbusGroup>()
                .OrderBy(x => x.Sort)
                .ToListAsync();
            return View(new EventbusRegisterListViewModel() { Page = page });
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
            var register = await _eventPublishService.GetRegisterByIdAsync(id);
            if (register == null)
            {
                TempData["Error"] = "注册事件不存在，无法发布消息";
                return Redirect("Index");
            }
            var applications = await _db.Queryable<Applications>()
                .OrderBy(x => x.ClientId)
                .ToListAsync();
            var viewModel = new EventbusRegisterPublishViewModel
            {
                Register = register,
                Applications = applications,
                Request = new EventbusRegisterPublishRequest
                {
                    RegisterId = register.Id,
                    ClientId = "eventbus",
                    EventId = IdGenerateExtension.NewSequentialGuid(),
                    BizNo = GenerateBizNo(),
                    EventData = register.EventParams,
                },
            };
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
            var register = await _eventPublishService.GetRegisterByIdAsync(request.RegisterId);
            if (register == null)
            {
                TempData["Error"] = "注册事件不存在，无法发布消息";
                return Redirect("Index");
            }
            if (string.IsNullOrEmpty(request.ClientId))
            {
                return await PublishErrorAsync("请选择发布应用", register, request);
            }
            // var application = await _db.Queryable<Applications>()
            //     .Where(x => x.ClientId == request.ClientId)
            //     .FirstAsync();
            // if (application == null)
            // {
            //     return await PublishErrorAsync("所选发布应用不存在", register, request);
            // }
            if (string.IsNullOrWhiteSpace(request.EventData))
            {
                return await PublishErrorAsync("事件数据不能为空", register, request);
            }
            try
            {
                await _eventPublishService.PublishAsync(register, new EventPublishCommand
                {
                    ClientId = request.ClientId,
                    EventId = request.EventId,
                    BizNo = request.BizNo,
                    EventData = request.EventData,
                    Remark = request.Remark,
                    CreatedBy = "1",
                    CreatedName = "1",
                }, HttpContext.RequestAborted);
            }
            catch (BusOperationException ex)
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
        public async Task<ResultMessage<int>> SimulatePublishAsync([FromBody] EventbusRegisterSimulatePublishRequest request)
        {
            var result = new ResultMessage<int>();
            if (request == null || string.IsNullOrEmpty(request.RegisterId))
            {
                return result.SetFail("注册事件id不能为空");
            }
            if (string.IsNullOrEmpty(request.ClientId))
            {
                return result.SetFail("请选择发布应用");
            }
            var register = await _eventPublishService.GetRegisterByIdAsync(request.RegisterId);
            if (register == null)
            {
                return result.SetFail("注册事件不存在，无法发布消息");
            }
            var eventData = string.IsNullOrWhiteSpace(request.EventData)
                ? register.EventParams
                : request.EventData;
            if (string.IsNullOrWhiteSpace(eventData))
            {
                return result.SetFail("事件数据不能为空");
            }
            var count = request.Count <= 0 ? 100 : request.Count;
            if (count > 1000)
            {
                return result.SetFail("单次模拟发布数量不能超过1000条");
            }

            var ct = HttpContext.RequestAborted;
            var successCount = 0;
            var failCount = 0;
            var batchNo = DateTime.Now.ToString("yyyyMMddHHmmssfff");
            for (var i = 0; i < count; i++)
            {
                if (ct.IsCancellationRequested)
                {
                    break;
                }
                try
                {
                    await _eventPublishService.PublishAsync(register, new EventPublishCommand
                    {
                        ClientId = request.ClientId,
                        EventId = IdGenerateExtension.NewSequentialGuid(),
                        BizNo = $"SIM{batchNo}{i + 1:D4}",
                        EventData = eventData,
                        Remark = request.Remark,
                        CreatedBy = "1",
                        CreatedName = "1",
                    }, ct);
                    successCount++;
                }
                catch (Exception ex)
                {
                    failCount++;
                    _logger.LogError(ex, "【事件总线】，模拟发布消息失败，RegisterId：{RegisterId}，序号：{Index}", request.RegisterId, i + 1);
                }
            }
            if (successCount == 0)
            {
                return result.SetFail($"模拟发布消息失败，共 {count} 条全部失败");
            }
            result.SetSuccess(successCount);
            result.Msg = failCount > 0
                ? $"模拟发布完成，成功 {successCount} 条，失败 {failCount} 条"
                : $"模拟发布完成，成功 {successCount} 条";
            return result;
        }

        private async Task<IActionResult> PublishErrorAsync(string error, EventbusRegisterList register, EventbusRegisterPublishRequest request)
        {
            var applications = await _db.Queryable<Applications>()
                .OrderBy(x => x.ClientId)
                .ToListAsync();
            ViewData["Error"] = error;
            return View(new EventbusRegisterPublishViewModel
            {
                Register = register,
                Applications = applications,
                Request = request,
            });
        }

        /// <summary>
        /// 生成业务编号：ord_ + 4 位随机数（如 ord_0001）
        /// </summary>
        private static string GenerateBizNo()
        {
            return "ord_" + Random.Shared.Next(1, 10000).ToString("D4");
        }

        private static readonly JsonSerializerOptions _signJsonOptions = new JsonSerializerOptions
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };

        /// <summary>
        /// 注册事件-获取参数签名（展示签名参数拼接过程）
        /// </summary>
        [HttpPost("GetSign")]
        public async Task<IActionResult> GetSign(string id, string parameters, string secret)
        {
            if (string.IsNullOrEmpty(id))
            {
                return Json(new { success = false, message = "缺少注册事件id" });
            }
            var register = await _db.Queryable<EventbusRegisterList>()
                .Where(x => x.Id == id)
                .FirstAsync();
            if (register == null)
            {
                return Json(new { success = false, message = "注册事件不存在" });
            }

            var raw = string.IsNullOrWhiteSpace(parameters) ? register.EventParams : parameters;
            if (string.IsNullOrWhiteSpace(raw))
            {
                return Json(new { success = false, message = "请输入请求参数或配置事件参数示例" });
            }

            Dictionary<string, object> dict;
            try
            {
                dict = JsonSerializer.Deserialize<Dictionary<string, object>>(raw, _signJsonOptions);
            }
            catch
            {
                return Json(new { success = false, message = "请求参数不是合法的json对象" });
            }
            if (dict == null || dict.Count == 0)
            {
                return Json(new { success = false, message = "请求参数不是合法的json对象" });
            }

            secret ??= string.Empty;
            var paramList = new List<object>();
            var concat = string.Empty;
            foreach (var item in dict.OrderBy(x => x.Key))
            {
                if (item.Key.ToLower() == "sign")
                {
                    continue;
                }
                var value = $"{item.Value}";
                paramList.Add(new { key = item.Key.ToLower(), value });
                concat += $"{item.Key.ToLower()}={value}&";
            }
            var signData = concat + secret;
            var sign = EncryptExtension.GetSignMd5(dict, secret);

            return Json(new
            {
                success = true,
                eventName = register.EventName,
                eventCode = register.EventCode,
                raw,
                parameters = paramList,
                concat,
                secret,
                signData,
                sign,
            });
        }

        /// <summary>
        /// 计算发布消息签名（根据发布应用 ClientSecret 与事件数据自动生成）
        /// </summary>
        [HttpPost("GetPublishSign")]
        public async Task<IActionResult> GetPublishSign(string clientId, string eventData)
        {
            if (string.IsNullOrWhiteSpace(clientId))
            {
                return Json(new { success = false, message = "发布应用不能为空" });
            }
            if (string.IsNullOrWhiteSpace(eventData))
            {
                return Json(new { success = false, message = "事件数据不能为空" });
            }

            var application = await _db.Queryable<Applications>()
                .Where(x => x.ClientId == clientId)
                .FirstAsync();
            if (application == null || application.Status != 1)
            {
                return Json(new { success = false, message = "发布应用不存在或已禁用" });
            }

            Dictionary<string, object> dict;
            try
            {
                dict = JsonSerializer.Deserialize<Dictionary<string, object>>(eventData, _signJsonOptions);
            }
            catch
            {
                return Json(new { success = false, message = "事件数据不是合法的json对象" });
            }
            if (dict == null || dict.Count == 0)
            {
                return Json(new { success = false, message = "事件数据不是合法的json对象" });
            }

            var sign = EncryptExtension.GetSignMd5(dict, application.ClientSecret);
            return Json(new { success = true, sign });
        }

        /// <summary>
        /// 注册事件-新增
        /// </summary>
        /// <returns></returns>
        [HttpGet("Create")]
        public async Task<IActionResult> Create()
        {
            ViewBag.Groups = await _db.Queryable<EventbusGroup>()
                .OrderBy(x => x.Sort)
                .ToListAsync();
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
            if (string.IsNullOrEmpty(request.EventCode))
            {
                ViewData["Error"] = "事件编码不能为空";
                return await Create();
            }
            if (string.IsNullOrEmpty(request.EventName))
            {
                ViewData["Error"] = "事件名称不能为空";
                return await Create();
            }
            if (string.IsNullOrEmpty(request.GroupCode))
            {
                ViewData["Error"] = "请选择事件分组";
                return await Create();
            }
            var group = await _db.Queryable<EventbusGroup>()
                .Where(x => x.GroupCode == request.GroupCode)
                .FirstAsync();
            if (group == null)
            {
                ViewData["Error"] = "事件分组不存在";
                return await Create();
            }
            var isExists = await _db.Queryable<EventbusRegisterList>()
                .Where(x => x.EventName == request.EventName)
                .AnyAsync();
            if (isExists)
            {
                ViewData["Error"] = "请勿重复注册名称相同的事件";
                return await Create();
            }
            var isCodeExists = await _db.Queryable<EventbusRegisterList>()
                .Where(x => x.EventCode == request.EventCode)
                .AnyAsync();
            if (isCodeExists)
            {
                ViewData["Error"] = "请勿重复注册编码相同的事件";
                return await Create();
            }
            var model = new EventbusRegisterList
            {
                Id = IdGenerateExtension.NewSequentialGuid(),
                EventCode = request.EventCode,
                EventName = request.EventName,
                EventParams = request.EventParams,
                GroupCode = group.GroupCode,
                GroupName = group.GroupName,
                CreatedTime = DateTime.Now,
            };
            var result = await _db.Insertable<EventbusRegisterList>(model).ExecuteCommandAsync();
            if (result <= 0)
            {
                ViewData["Error"] = "注册事件失败";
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
            var model = await _db.Queryable<EventbusRegisterList>()
                .Where(x => x.Id == id)
                .FirstAsync();
            if (model == null)
            {
                return Redirect("Index");
            }
            ViewBag.Groups = await _db.Queryable<EventbusGroup>()
                .OrderBy(x => x.Sort)
                .ToListAsync();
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
            var model = await _db.Queryable<EventbusRegisterList>()
                .Where(x => x.Id == request.Id)
                .FirstAsync();
            if (model == null)
            {
                return Redirect("Index");
            }
            ViewBag.Groups = await _db.Queryable<EventbusGroup>()
                .OrderBy(x => x.Sort)
                .ToListAsync();
            if (string.IsNullOrEmpty(request.EventCode))
            {
                ViewData["Error"] = "事件编码不能为空";
                return View(model);
            }
            if (string.IsNullOrEmpty(request.EventName))
            {
                ViewData["Error"] = "事件名称不能为空";
                return View(model);
            }
            if (string.IsNullOrEmpty(request.GroupCode))
            {
                ViewData["Error"] = "请选择事件分组";
                return View(model);
            }
            var group = await _db.Queryable<EventbusGroup>()
                .Where(x => x.GroupCode == request.GroupCode)
                .FirstAsync();
            if (group == null)
            {
                ViewData["Error"] = "事件分组不存在";
                return View(model);
            }
            var isExists = await _db.Queryable<EventbusRegisterList>()
                .Where(x => x.EventName == request.EventName && x.Id != request.Id)
                .AnyAsync();
            if (isExists)
            {
                ViewData["Error"] = "请勿重复注册名称相同的事件";
                return View(model);
            }
            var isCodeExists = await _db.Queryable<EventbusRegisterList>()
                .Where(x => x.EventCode == request.EventCode && x.Id != request.Id)
                .AnyAsync();
            if (isCodeExists)
            {
                ViewData["Error"] = "请勿重复注册编码相同的事件";
                return View(model);
            }
            model.EventCode = request.EventCode;
            model.EventName = request.EventName;
            model.EventParams = request.EventParams;
            model.GroupCode = group.GroupCode;
            model.GroupName = group.GroupName;
            var result = await _db.Updateable(model).ExecuteCommandAsync();
            if (result <= 0)
            {
                ViewData["Error"] = "保存失败";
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
            var model = await _db.Queryable<EventbusRegisterList>()
                .Where(x => x.Id == id)
                .FirstAsync();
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
            var result = await _db.Deleteable<EventbusRegisterList>().Where(x => x.Id == id).ExecuteCommandAsync();
            if (result <= 0)
            {
                ViewData["Error"] = "删除失败";
                return View();
            }
            return Redirect("Index");
        }
    }
}
