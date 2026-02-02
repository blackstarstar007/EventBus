using DotNetCore.EventBus.Infrastructure.Kafka;
using DotNetCore.EventBus.Infrastructure.Options;
using DotNetCore.EventBus.Infrastructure.Redis;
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
        private readonly IOptions<EventbusOptions> _kafkaOptions;
        private readonly KafkaConsumerClient _kafkaConsumerClient;
        private readonly KafkaProduceClient _kafkaProduceClient;
        private readonly ISqlSugarClient _db;
        private readonly IRedisService _redisService;

        public EventRegisterController(ILogger<EventRegisterController> logger,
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
        public IActionResult Index()
        {
            return View();
        }
    }
}
