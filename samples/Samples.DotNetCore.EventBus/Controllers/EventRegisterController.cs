using DotNetCore.EventBus.Infrastructure.Dto;
using DotNetCore.EventBus.Infrastructure.IdGenerate;
using DotNetCore.EventBus.Infrastructure.Models;
using DotNetCore.EventBus.Infrastructure.Options;
using DotNetCore.EventBus.Infrastructure.Paged;
using DotNetCore.EventBus.Infrastructure.Redis;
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
        private readonly IOptions<EventbusOptions> _kafkaOptions;
        // private readonly KafkaConsumerClient _kafkaConsumerClient;
        // private readonly KafkaProduceClient _kafkaProduceClient;
        private readonly ISqlSugarClient _db;
        private readonly IRedisService _redisService;

        public EventRegisterController(ILogger<EventRegisterController> logger,
            IOptions<EventbusOptions> kafkaOptions,
            // KafkaConsumerClient kafkaConsumerClient,
            // KafkaProduceClient kafkaProduceClient,
            ISqlSugarClient db,
            IRedisService redisService)
        {
            _logger = logger;
            _kafkaOptions = kafkaOptions;
            // _kafkaConsumerClient = kafkaConsumerClient;
            // _kafkaProduceClient = kafkaProduceClient;
            _db = db;
            _redisService = redisService;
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
