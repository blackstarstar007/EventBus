using DotNetCore.EventBus.Infrastructure.Dto;
using DotNetCore.EventBus.Infrastructure.Kafka;
using DotNetCore.EventBus.Infrastructure.Models;
using DotNetCore.EventBus.Infrastructure.Options;
using DotNetCore.EventBus.Infrastructure.Paged;
using DotNetCore.EventBus.Infrastructure.Redis;
using DotNetCore.EventBus.Infrastructure.Results;
using DotNetCore.EventBus.Infrastructure.ViewModel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using SqlSugar;

namespace Samples.DotNetCore.EventBus.Controllers
{
    /// <summary>
    /// 事件组控制器
    /// </summary>
    [Route("[controller]")]
    public class EventGroupController : Controller
    {
        private readonly ILogger<EventGroupController> _logger;
        private readonly IOptions<EventbusOptions> _kafkaOptions;
        private readonly KafkaConsumerClient _kafkaConsumerClient;
        private readonly KafkaProduceClient _kafkaProduceClient;
        private readonly ISqlSugarClient _db;
        private readonly IRedisService _redisService;

        public EventGroupController(ILogger<EventGroupController> logger,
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

        [HttpGet("Index")]
        public async Task<IActionResult> Index(EventGroupRequest request)
        {
            var result = new ResultMessage<PaginationViewModel<EventGroupResponse>>();
            RefAsync<int> total = new();
            var data = await _db.Queryable<EventGroup>()
                 .WhereIF(!string.IsNullOrEmpty(request.GroupName), x => x.GroupName == request.GroupName)
                .Select(x => new EventGroupResponse()
                {
                    Id = x.Id,
                    GroupCode = x.GroupCode,
                    GroupName = x.GroupName,
                    Sort = x.Sort,
                    CreatedBy = x.CreatedBy,
                    CreatedName = x.CreatedName,
                    CreatedTime = x.CreatedTime,
                })
                .OrderByDescending(x => x.CreatedTime)
                .ToPageListAsync(request.PageIndex, request.PageSize, total);
            var page = new PaginationViewModel<EventGroupResponse>(request.PageIndex, request.PageSize, data, total);
            return View(new EventGroupViewModel() { Page = page });
        }


    }
}
