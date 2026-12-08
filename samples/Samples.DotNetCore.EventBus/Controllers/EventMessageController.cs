using DotNetCore.EventBus.Infrastructure.Abstractions;
using DotNetCore.EventBus.Infrastructure.Dto;
using DotNetCore.EventBus.Infrastructure.IdGenerate;
using DotNetCore.EventBus.Infrastructure.Models;
using DotNetCore.EventBus.Infrastructure.Models.Enums;
using DotNetCore.EventBus.Infrastructure.Options;
using DotNetCore.EventBus.Infrastructure.Redis;
using DotNetCore.EventBus.Infrastructure.ViewModel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SqlSugar;

namespace Samples.DotNetCore.EventBus.Controllers
{
    /// <summary>
    /// 事件消息控制器
    /// </summary>
    [Route("[controller]")]
    public class EventMessageController : Controller
    {
        private readonly ILogger<EventMessageController> _logger;
        private readonly IOptions<EventbusOptions> _kafkaOptions;
        // private readonly KafkaConsumerClient _kafkaConsumerClient;
        // private readonly KafkaProduceClient _kafkaProduceClient;
        private readonly ISqlSugarClient _db;
        private readonly IRedisService _redisService;
        private readonly IQueueProducer _queueProducer;

        public EventMessageController(ILogger<EventMessageController> logger,
            IOptions<EventbusOptions> kafkaOptions,
            // KafkaConsumerClient kafkaConsumerClient,
            // KafkaProduceClient kafkaProduceClient,
            ISqlSugarClient db,
            IRedisService redisService,
            IQueueProducer queueProducer)
        {
            _logger = logger;
            _kafkaOptions = kafkaOptions;
            // _kafkaConsumerClient = kafkaConsumerClient;
            // _kafkaProduceClient = kafkaProduceClient;
            _db = db;
            _redisService = redisService;
            _queueProducer = queueProducer;
        }

        /// <summary>
        /// 发布消息列表
        /// </summary>
        [HttpGet("Index")]
        public async Task<IActionResult> Index(GetEventbusPublishMessageRecordRequest request)
        {
            RefAsync<int> total = new();
            var data = await _db.Queryable<EventbusPublishMessageRecord>()
                .WhereIF(!string.IsNullOrEmpty(request.ClientId), x => x.ClientId == request.ClientId)
                .WhereIF(!string.IsNullOrEmpty(request.BizNo), x => x.BizNo == request.BizNo)
                .WhereIF(!string.IsNullOrEmpty(request.EventId), x => x.EventId == request.EventId)
                .WhereIF(!string.IsNullOrEmpty(request.EventName), x => x.EventName == request.EventName)
                .WhereIF(request.Status.HasValue, x => x.Status == request.Status)
                .Select(x => new EventbusPublishMessageRecordResponse()
                {
                    Id = x.Id,
                    ClientId = x.ClientId,
                    BizNo = x.BizNo,
                    EventId = x.EventId,
                    EventCode = x.EventCode,
                    EventName = x.EventName,
                    GroupCode = x.GroupCode,
                    GroupName = x.GroupName,
                    Status = x.Status,
                    TryCount = x.TryCount,
                    Remark = x.Remark,
                    CreatedBy = x.CreatedBy,
                    CreatedName = x.CreatedName,
                    CreatedTime = x.CreatedTime,
                    SubscribeRecordCount = SqlFunc.Subqueryable<EventbusSubscribeMessageRecord>()
                        .Where(s => s.EventId == x.EventId)
                        .Count(),
                })
                .OrderByDescending(x => x.CreatedTime)
                .ToPageListAsync(request.PageIndex, request.PageSize, total);
            var page = new PaginationViewModel<EventbusPublishMessageRecordResponse>(request.PageIndex, request.PageSize, data, total);
            return View(new EventMessageListViewModel() { Page = page });
        }

        /// <summary>
        /// 查看消息事件数据
        /// </summary>
        [HttpGet("GetEventData")]
        public async Task<IActionResult> GetEventData(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return Json(new { success = false, message = "缺少消息id" });
            }
            var record = await _db.Queryable<EventbusPublishMessageRecord>()
                .Where(x => x.Id == id)
                .Select(x => new { x.EventData })
                .FirstAsync();
            if (record == null)
            {
                return Json(new { success = false, message = "消息不存在" });
            }
            return Json(new { success = true, eventData = record.EventData });
        }

        /// <summary>
        /// 新增消息
        /// </summary>
        [HttpGet("Create")]
        public async Task<IActionResult> Create()
        {
            await LoadRegisterEventsAsync();
            await LoadApplicationsAsync();
            return View(new EventMessageCreateRequest());
        }

        /// <summary>
        /// 新增消息
        /// </summary>
        [HttpPost("Create")]
        public async Task<IActionResult> Create([FromForm] EventMessageCreateRequest request)
        {
            if (string.IsNullOrEmpty(request.ClientId))
            {
                return await CreateErrorAsync("请选择发布应用", request);
            }
            if (string.IsNullOrEmpty(request.EventName))
            {
                return await CreateErrorAsync("请选择事件", request);
            }
            var register = await _db.Queryable<EventbusRegisterList>()
                .Where(x => x.EventName == request.EventName)
                .FirstAsync();
            if (register == null)
            {
                return await CreateErrorAsync("所选事件不存在，请重新选择", request);
            }
            if (string.IsNullOrWhiteSpace(request.EventData))
            {
                return await CreateErrorAsync("事件数据不能为空", request);
            }

            var eventId = string.IsNullOrWhiteSpace(request.EventId)
                ? IdGenerateExtension.NewSequentialGuid()
                : request.EventId.Trim();
            var isEventIdExists = await _db.Queryable<EventbusPublishMessageRecord>()
                .Where(x => x.EventId == eventId)
                .AnyAsync();
            if (isEventIdExists)
            {
                return await CreateErrorAsync($"事件ID【{eventId}】已存在，请更换后重试", request);
            }

            var model = new EventbusPublishMessageRecord()
            {
                Id = IdGenerateExtension.NewSequentialGuid(),
                ClientId = request.ClientId,
                BizNo = request.BizNo?.Trim(),
                EventId = eventId,
                EventCode = register.EventCode,
                EventName = register.EventName,
                GroupCode = register.GroupCode,
                GroupName = register.GroupName,
                EventData = request.EventData,
                Status = (int)EventStatusEnums.Unprocessed,
                TryCount = 0,
                Remark = request.Remark,
                CreatedBy = "1",
                CreatedName = "1",
                CreatedTime = DateTime.Now,
            };
            var result = await _db.Insertable(model).ExecuteCommandAsync();
            if (result <= 0)
            {
                return await CreateErrorAsync("创建失败", request);
            }
            await _queueProducer.EnqueueAsync(register.GroupCode, register.EventCode, model.EventId, request.EventData, HttpContext.RequestAborted);

            // var topicName = $"{_kafkaOptions.Value.TopicPrefix}_{register.EventName}";
            // var message = new EventBusPublishRequest()
            // {
            //     ClientId = model.ClientId,
            //     EventId = model.EventId,
            //     EventName = model.EventName,
            //     EventData = model.EventData,
            // };
            // var produced = await _kafkaProduceClient.Produce(topicName, message);
            // if (!produced)
            // {
            //     _logger.LogError("【事件消息】，新增消息推送失败，消息id：{EventId}", model.EventId);
            //     await _db.Updateable<EventbusPublishMessageRecord>()
            //         .SetColumns(x => x.Status == (int)EventStatusEnums.Failed)
            //         .SetColumns(x => x.Remark == "消息推送失败，可在列表中重试")
            //         .Where(x => x.Id == model.Id)
            //         .ExecuteCommandAsync();
            //     TempData["Error"] = "消息记录已创建，但推送失败，可在列表中重试";
            //     return Redirect("Index");
            // }
            TempData["Success"] = "消息已发布";
            return Redirect("Index");
        }

        /// <summary>
        /// 删除消息及其订阅执行记录
        /// </summary>
        [HttpPost("Delete")]
        public async Task<IActionResult> Delete(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return Redirect("Index");
            }
            var record = await _db.Queryable<EventbusPublishMessageRecord>()
                .Where(x => x.Id == id)
                .FirstAsync();
            if (record == null)
            {
                return Redirect("Index");
            }
            await _db.Deleteable<EventbusSubscribeMessageRecord>()
                .Where(x => x.EventId == record.EventId)
                .ExecuteCommandAsync();
            await _db.Deleteable<EventbusPublishMessageRecord>()
                .Where(x => x.Id == id)
                .ExecuteCommandAsync();
            TempData["Success"] = "消息已删除";
            return Redirect("Index");
        }

        /// <summary>
        /// 发布消息详情及分页查看订阅执行记录
        /// </summary>
        [HttpGet("Detail")]
        public async Task<IActionResult> Detail(string id, int pageIndex = 1)
        {
            if (string.IsNullOrEmpty(id))
            {
                return Redirect("Index");
            }
            var publish = await _db.Queryable<EventbusPublishMessageRecord>()
                .Where(x => x.Id == id)
                .FirstAsync();
            if (publish == null)
            {
                return Redirect("Index");
            }

            RefAsync<int> total = new();
            var records = await _db.Queryable<EventbusSubscribeMessageRecord>()
                .Where(x => x.EventId == publish.EventId)
                .Select(x => new EventbusSubscribeMessageRecordResponse()
                {
                    Id = x.Id,
                    EventId = x.EventId,
                    EventCode = x.EventCode,
                    EventName = x.EventName,
                    SubscribeId = x.SubscribeId,
                    SubscribeClientId = x.SubscribeClientId,
                    Status = x.Status,
                    RequestUrl = x.RequestUrl,
                    ResponseStatus = x.ResponseStatus,
                    Remark = x.Remark,
                    CreatedBy = x.CreatedBy,
                    CreatedName = x.CreatedName,
                    CreatedTime = x.CreatedTime,
                })
                .OrderByDescending(x => x.CreatedTime)
                .ToPageListAsync(pageIndex, 10, total);
            var page = new PaginationViewModel<EventbusSubscribeMessageRecordResponse>(pageIndex, 10, records, total);
            return View(new EventMessageDetailViewModel() { Publish = publish, Records = page });
        }

        /// <summary>
        /// 订阅应用执行记录列表
        /// </summary>
        [HttpGet("SubscribeRecords")]
        public async Task<IActionResult> SubscribeRecords(GetEventbusSubscribeMessageRecordRequest request)
        {
            RefAsync<int> total = new();
            var data = await _db.Queryable<EventbusSubscribeMessageRecord>()
                .WhereIF(!string.IsNullOrEmpty(request.SubscribeClientId), x => x.SubscribeClientId == request.SubscribeClientId)
                .WhereIF(!string.IsNullOrEmpty(request.EventId), x => x.EventId == request.EventId)
                .WhereIF(!string.IsNullOrEmpty(request.EventName), x => x.EventName == request.EventName)
                .WhereIF(request.Status.HasValue, x => x.Status == request.Status)
                .Select(x => new EventbusSubscribeMessageRecordResponse()
                {
                    Id = x.Id,
                    EventId = x.EventId,
                    EventCode = x.EventCode,
                    EventName = x.EventName,
                    SubscribeId = x.SubscribeId,
                    SubscribeClientId = x.SubscribeClientId,
                    Status = x.Status,
                    RequestUrl = x.RequestUrl,
                    ResponseStatus = x.ResponseStatus,
                    Remark = x.Remark,
                    CreatedBy = x.CreatedBy,
                    CreatedName = x.CreatedName,
                    CreatedTime = x.CreatedTime,
                })
                .OrderByDescending(x => x.CreatedTime)
                .ToPageListAsync(request.PageIndex, request.PageSize, total);
            var page = new PaginationViewModel<EventbusSubscribeMessageRecordResponse>(request.PageIndex, request.PageSize, data, total);
            return View(page);
        }

        /// <summary>
        /// 查看订阅应用执行记录的请求接口详情
        /// </summary>
        [HttpGet("GetSubscribeRecordDetail")]
        public async Task<IActionResult> GetSubscribeRecordDetail(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return Json(new { success = false, message = "缺少记录id" });
            }
            var record = await _db.Queryable<EventbusSubscribeMessageRecord>()
                .Where(x => x.Id == id)
                .Select(x => new
                {
                    x.EventName,
                    x.EventCode,
                    x.EventId,
                    x.SubscribeClientId,
                    x.RequestUrl,
                    x.RequestContent,
                    x.ResponseStatus,
                    x.ResponseContent,
                    x.Remark,
                    x.Status,
                })
                .FirstAsync();
            if (record == null)
            {
                return Json(new { success = false, message = "执行记录不存在" });
            }
            return Json(new
            {
                success = true,
                eventName = record.EventName,
                eventCode = record.EventCode,
                eventId = record.EventId,
                subscribeClientId = record.SubscribeClientId,
                requestUrl = record.RequestUrl,
                requestContent = record.RequestContent,
                responseStatus = record.ResponseStatus,
                responseContent = record.ResponseContent,
                remark = record.Remark,
                status = record.Status,
            });
        }

        /// <summary>
        /// 重试发布消息：重新推送到消息队列并重置处理状态
        /// </summary>
        [HttpPost("Retry")]
        public async Task<IActionResult> Retry(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return Redirect("Index");
            }
            var record = await _db.Queryable<EventbusPublishMessageRecord>()
                .Where(x => x.Id == id)
                .FirstAsync();
            if (record == null)
            {
                return Redirect("Index");
            }

            var groupMap = await LoadGroupMapAsync(new[] { record.EventCode });
            await RetryRecordAsync(record, groupMap, HttpContext.RequestAborted);
            TempData["Success"] = "已重新推送消息，等待订阅应用处理";
            return Redirect("Index");
        }

        /// <summary>
        /// 批量重试：将勾选的消息重新推送到消息队列
        /// </summary>
        [HttpPost("BatchRetry")]
        public async Task<IActionResult> BatchRetry([FromForm] List<string> ids)
        {
            var selected = (ids ?? new List<string>())
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim())
                .Distinct()
                .Take(200)
                .ToList();
            if (selected.Count == 0)
            {
                TempData["Error"] = "请先勾选要重试的消息";
                return Redirect("Index");
            }

            var records = await _db.Queryable<EventbusPublishMessageRecord>()
                .Where(x => selected.Contains(x.Id))
                .ToListAsync();
            if (records.Count == 0)
            {
                TempData["Error"] = "未找到所选消息";
                return Redirect("Index");
            }

            var groupMap = await LoadGroupMapAsync(records.Select(x => x.EventCode));
            var ct = HttpContext.RequestAborted;
            var successCount = 0;
            foreach (var record in records)
            {
                if (ct.IsCancellationRequested)
                {
                    break;
                }
                try
                {
                    await RetryRecordAsync(record, groupMap, ct);
                    successCount++;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "【事件消息】，批量重试失败，消息id：{EventId}", record.EventId);
                }
            }

            TempData[successCount == records.Count ? "Success" : "Error"] =
                $"批量重试完成，成功 {successCount} 条，失败 {records.Count - successCount} 条";
            return Redirect("Index");
        }

        private async Task RetryRecordAsync(EventbusPublishMessageRecord record,
            IReadOnlyDictionary<string, string> groupMap, CancellationToken ct)
        {
            await _db.Updateable<EventbusPublishMessageRecord>()
                .SetColumns(x => x.Status == (int)EventStatusEnums.Unprocessed)
                .SetColumns(x => x.TryCount == (record.TryCount ?? 0) + 1)
                .SetColumns(x => x.ClaimToken == "")
                .SetColumns(x => x.ClaimExpireTime == null)
                .SetColumns(x => x.NextRetryTime == null)
                .Where(x => x.Id == record.Id)
                .ExecuteCommandAsync(ct);

            if (groupMap.TryGetValue(record.EventCode ?? string.Empty, out var groupCode))
            {
                await _queueProducer.EnqueueAsync(groupCode, record.EventCode, record.EventId, record.EventData, ct);
            }
        }

        private async Task<Dictionary<string, string>> LoadGroupMapAsync(IEnumerable<string> eventCodes)
        {
            var codes = (eventCodes ?? Enumerable.Empty<string>())
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct()
                .ToList();
            var map = new Dictionary<string, string>();
            if (codes.Count == 0)
            {
                return map;
            }
            var registers = await _db.Queryable<EventbusRegisterList>()
                .Where(x => codes.Contains(x.EventCode))
                .ToListAsync();
            foreach (var register in registers)
            {
                if (!string.IsNullOrWhiteSpace(register.EventCode) && !map.ContainsKey(register.EventCode))
                {
                    map[register.EventCode] = register.GroupCode;
                }
            }
            return map;
        }

        private async Task<IActionResult> CreateErrorAsync(string error, EventMessageCreateRequest request)
        {
            await LoadRegisterEventsAsync(request.EventName);
            await LoadApplicationsAsync(request.ClientId);
            ViewData["Error"] = error;
            return View(request);
        }

        private async Task LoadRegisterEventsAsync(string selectedEventName = "")
        {
            ViewBag.RegisterEvents = await _db.Queryable<EventbusRegisterList>()
                .OrderBy(x => x.GroupCode)
                .OrderBy(x => x.EventName)
                .ToListAsync();
            ViewBag.SelectedEventName = selectedEventName;
        }

        private async Task LoadApplicationsAsync(string selectedClientId = "")
        {
            ViewBag.Applications = await _db.Queryable<Applications>()
                .OrderBy(x => x.ClientId)
                .ToListAsync();
            ViewBag.SelectedClientId = selectedClientId;
        }
    }
}
