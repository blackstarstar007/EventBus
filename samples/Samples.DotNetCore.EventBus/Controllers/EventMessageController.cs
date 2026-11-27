using DotNetCore.EventBus.Infrastructure.Dto;
using DotNetCore.EventBus.Infrastructure.Kafka;
using DotNetCore.EventBus.Infrastructure.Models;
using DotNetCore.EventBus.Infrastructure.Models.Enums;
using DotNetCore.EventBus.Infrastructure.Options;
using DotNetCore.EventBus.Infrastructure.Redis;
using DotNetCore.EventBus.Infrastructure.ViewModel;
using Microsoft.AspNetCore.Mvc;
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
        private readonly KafkaConsumerClient _kafkaConsumerClient;
        private readonly KafkaProduceClient _kafkaProduceClient;
        private readonly ISqlSugarClient _db;
        private readonly IRedisService _redisService;

        public EventMessageController(ILogger<EventMessageController> logger,
            IOptions<EventbusOptions> kafkaOptions,
            KafkaConsumerClient kafkaConsumerClient,
            KafkaProduceClient kafkaProduceClient,
            ISqlSugarClient db,
            IRedisService redisService)
        {
            _logger = logger;
            _kafkaOptions = kafkaOptions;
            _kafkaConsumerClient = kafkaConsumerClient;
            _kafkaProduceClient = kafkaProduceClient;
            _db = db;
            _redisService = redisService;
        }

        /// <summary>
        /// 发布消息列表
        /// </summary>
        [HttpGet("Index")]
        public async Task<IActionResult> Index(GetEventPublishMessageRecordRequest request)
        {
            RefAsync<int> total = new();
            var data = await _db.Queryable<EventPublishMessageRecord>()
                .WhereIF(!string.IsNullOrEmpty(request.ClientId), x => x.ClientId == request.ClientId)
                .WhereIF(!string.IsNullOrEmpty(request.EventId), x => x.EventId == request.EventId)
                .WhereIF(!string.IsNullOrEmpty(request.EventName), x => x.EventName == request.EventName)
                .WhereIF(request.Status.HasValue, x => x.Status == request.Status)
                .Select(x => new EventPublishMessageRecordResponse()
                {
                    Id = x.Id,
                    ClientId = x.ClientId,
                    EventId = x.EventId,
                    EventCode = x.EventCode,
                    EventName = x.EventName,
                    EventData = x.EventData,
                    Status = x.Status,
                    TryCount = x.TryCount,
                    Remark = x.Remark,
                    CreatedBy = x.CreatedBy,
                    CreatedName = x.CreatedName,
                    CreatedTime = x.CreatedTime,
                    SubscribeRecordCount = SqlFunc.Subqueryable<EventSubscribeMessageRecord>()
                        .Where(s => s.EventId == x.EventId)
                        .Count(),
                })
                .OrderByDescending(x => x.CreatedTime)
                .ToPageListAsync(request.PageIndex, request.PageSize, total);
            var page = new PaginationViewModel<EventPublishMessageRecordResponse>(request.PageIndex, request.PageSize, data, total);
            return View(new EventMessageListViewModel() { Page = page });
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
            var publish = await _db.Queryable<EventPublishMessageRecord>()
                .Where(x => x.Id == id)
                .FirstAsync();
            if (publish == null)
            {
                return Redirect("Index");
            }

            RefAsync<int> total = new();
            var records = await _db.Queryable<EventSubscribeMessageRecord>()
                .Where(x => x.EventId == publish.EventId)
                .Select(x => new EventSubscribeMessageRecordResponse()
                {
                    Id = x.Id,
                    EventId = x.EventId,
                    EventCode = x.EventCode,
                    EventName = x.EventName,
                    SubscribeId = x.SubscribeId,
                    SubscribeClientId = x.SubscribeClientId,
                    Status = x.Status,
                    RequestUrl = x.RequestUrl,
                    RequestContent = x.RequestContent,
                    ResponseStatus = x.ResponseStatus,
                    ResponseContent = x.ResponseContent,
                    Remark = x.Remark,
                    CreatedBy = x.CreatedBy,
                    CreatedName = x.CreatedName,
                    CreatedTime = x.CreatedTime,
                })
                .OrderByDescending(x => x.CreatedTime)
                .ToPageListAsync(pageIndex, 10, total);
            var page = new PaginationViewModel<EventSubscribeMessageRecordResponse>(pageIndex, 10, records, total);
            return View(new EventMessageDetailViewModel() { Publish = publish, Records = page });
        }

        /// <summary>
        /// 订阅应用执行记录列表
        /// </summary>
        [HttpGet("SubscribeRecords")]
        public async Task<IActionResult> SubscribeRecords(GetEventSubscribeMessageRecordRequest request)
        {
            RefAsync<int> total = new();
            var data = await _db.Queryable<EventSubscribeMessageRecord>()
                .WhereIF(!string.IsNullOrEmpty(request.SubscribeClientId), x => x.SubscribeClientId == request.SubscribeClientId)
                .WhereIF(!string.IsNullOrEmpty(request.EventId), x => x.EventId == request.EventId)
                .WhereIF(!string.IsNullOrEmpty(request.EventName), x => x.EventName == request.EventName)
                .WhereIF(request.Status.HasValue, x => x.Status == request.Status)
                .Select(x => new EventSubscribeMessageRecordResponse()
                {
                    Id = x.Id,
                    EventId = x.EventId,
                    EventCode = x.EventCode,
                    EventName = x.EventName,
                    SubscribeId = x.SubscribeId,
                    SubscribeClientId = x.SubscribeClientId,
                    Status = x.Status,
                    RequestUrl = x.RequestUrl,
                    RequestContent = x.RequestContent,
                    ResponseStatus = x.ResponseStatus,
                    ResponseContent = x.ResponseContent,
                    Remark = x.Remark,
                    CreatedBy = x.CreatedBy,
                    CreatedName = x.CreatedName,
                    CreatedTime = x.CreatedTime,
                })
                .OrderByDescending(x => x.CreatedTime)
                .ToPageListAsync(request.PageIndex, request.PageSize, total);
            var page = new PaginationViewModel<EventSubscribeMessageRecordResponse>(request.PageIndex, request.PageSize, data, total);
            return View(page);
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
            var record = await _db.Queryable<EventPublishMessageRecord>()
                .Where(x => x.Id == id)
                .FirstAsync();
            if (record == null)
            {
                return Redirect("Index");
            }

            var topicName = $"{_kafkaOptions.Value.TopicPrefix}_{record.EventName}";
            var message = new EventBusPublishRequest()
            {
                ClientId = record.ClientId,
                EventId = record.EventId,
                EventName = record.EventName,
                EventData = record.EventData,
            };
            var produced = await _kafkaProduceClient.Produce(topicName, message);
            if (!produced)
            {
                _logger.LogError("【事件消息】，重试失败，消息id：{EventId}", record.EventId);
                TempData["Error"] = "重试失败，消息推送失败，请稍后再试";
                return Redirect("Index");
            }

            await _db.Updateable<EventPublishMessageRecord>()
                .SetColumns(x => x.Status == (int)EventStatusEnums.Unprocessed)
                .SetColumns(x => x.TryCount == (record.TryCount ?? 0) + 1)
                .Where(x => x.Id == record.Id)
                .ExecuteCommandAsync();
            TempData["Success"] = "已重新推送消息，等待订阅应用处理";
            return Redirect("Index");
        }
    }
}
