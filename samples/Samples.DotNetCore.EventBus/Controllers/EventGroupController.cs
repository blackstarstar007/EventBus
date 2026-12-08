using DotNetCore.EventBus.Infrastructure.Dto;
using DotNetCore.EventBus.Infrastructure.Models;
using DotNetCore.EventBus.Infrastructure.Options;
using DotNetCore.EventBus.Infrastructure.Paged;
using DotNetCore.EventBus.Infrastructure.Redis;
using DotNetCore.EventBus.Infrastructure.Results;
using DotNetCore.EventBus.Infrastructure.ViewModel;
using GroupOrder.EventBus.Worker.Host;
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
        // private readonly KafkaConsumerClient _kafkaConsumerClient;
        // private readonly KafkaProduceClient _kafkaProduceClient;
        private readonly ISqlSugarClient _db;
        private readonly IRedisService _redisService;
        private readonly IGroupConsumerManager _groupConsumerManager;

        public EventGroupController(ILogger<EventGroupController> logger,
            IOptions<EventbusOptions> kafkaOptions,
            // KafkaConsumerClient kafkaConsumerClient,
            // KafkaProduceClient kafkaProduceClient,
            ISqlSugarClient db,
            IRedisService redisService,
            IGroupConsumerManager groupConsumerManager)
        {
            _logger = logger;
            _kafkaOptions = kafkaOptions;
            // _kafkaConsumerClient = kafkaConsumerClient;
            // _kafkaProduceClient = kafkaProduceClient;
            _db = db;
            _redisService = redisService;
            _groupConsumerManager = groupConsumerManager;
        }

        /// <summary>
        /// 队列列表-首页
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        [HttpGet("Index")]
        public async Task<IActionResult> Index(EventbusGroupRequest request)
        {
            var result = new ResultMessage<PaginationViewModel<EventbusGroupResponse>>();
            RefAsync<int> total = new();
            var data = await _db.Queryable<EventbusGroup>()
                 .WhereIF(!string.IsNullOrEmpty(request.GroupName), x => x.GroupName == request.GroupName)
                .Select(x => new EventbusGroupResponse()
                {
                    Id = x.Id,
                    GroupCode = x.GroupCode,
                    GroupName = x.GroupName,
                    Sort = x.Sort,
                    CreatedBy = x.CreatedBy,
                    CreatedName = x.CreatedName,
                    CreatedTime = x.CreatedTime,
                    IsRunning = SqlFunc.IIF(x.IsRunning == true, true, false),
                    IsBuiltIn = SqlFunc.IIF(x.IsBuiltIn == true, true, false),
                })
                .OrderByDescending(x => x.CreatedTime)
                .ToPageListAsync(request.PageIndex, request.PageSize, total);
            var page = new PaginationViewModel<EventbusGroupResponse>(request.PageIndex, request.PageSize, data, total);
            return View(new EventbusGroupViewModel() { Page = page });
        }

        /// <summary>
        /// 队列列表-启动消费
        /// </summary>
        [HttpPost("Start")]
        public async Task<IActionResult> Start(string id)
        {
            var group = await _db.Queryable<EventbusGroup>()
                .Where(x => x.Id == id)
                .FirstAsync();
            if (group == null)
            {
                TempData["Error"] = "分组不存在";
                return Redirect("Index");
            }
            var topics = await _db.Queryable<EventbusRegisterList>()
                .Where(x => x.GroupCode == group.GroupCode)
                .Select(x => x.EventCode)
                .ToListAsync();
            var (ok, message) = await _groupConsumerManager.StartAsync(group.GroupCode, topics);
            if (!ok)
            {
                TempData["Error"] = message;
                return Redirect("Index");
            }
            group.IsRunning = true;
            await _db.Updateable(group)
                .UpdateColumns(x => new { x.IsRunning })
                .ExecuteCommandAsync();
            TempData["Success"] = $"分组【{group.GroupName}】{message}";
            return Redirect("Index");
        }

        /// <summary>
        /// 队列列表-停止消费
        /// </summary>
        [HttpPost("Stop")]
        public async Task<IActionResult> Stop(string id)
        {
            var group = await _db.Queryable<EventbusGroup>()
                .Where(x => x.Id == id)
                .FirstAsync();
            if (group == null)
            {
                TempData["Error"] = "分组不存在";
                return Redirect("Index");
            }
            var (ok, message) = await _groupConsumerManager.StopAsync(group.GroupCode);
            group.IsRunning = false;
            await _db.Updateable(group)
                .UpdateColumns(x => new { x.IsRunning })
                .ExecuteCommandAsync();
            TempData["Success"] = ok ? $"分组【{group.GroupName}】{message}" : $"分组【{group.GroupName}】已停止";
            return Redirect("Index");
        }

        /// <summary>
        /// 队列列表-运行日志
        /// </summary>
        [HttpGet("Logs")]
        public async Task<IActionResult> Logs(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return Redirect("Index");
            }
            var group = await _db.Queryable<EventbusGroup>()
                .Where(x => x.Id == id)
                .FirstAsync();
            if (group == null)
            {
                return Redirect("Index");
            }
            var viewModel = new EventbusGroupLogViewModel
            {
                Group = group,
                IsRunning = group.IsRunning == true,
                Logs = _groupConsumerManager.GetLogs(group.GroupCode).ToList(),
            };
            return View(viewModel);
        }

        /// <summary>
        /// 队列列表-运行日志（轮询接口）
        /// </summary>
        [HttpGet("GetLogs")]
        public async Task<IActionResult> GetLogs(string groupCode, int take = 200)
        {
            var group = await _db.Queryable<EventbusGroup>()
                .Where(x => x.GroupCode == groupCode)
                .FirstAsync();
            var logs = _groupConsumerManager.GetLogs(groupCode, take);
            return Json(new
            {
                success = true,
                isRunning = group?.IsRunning == true,
                logs,
            });
        }

        /// <summary>
        /// 队列列表-新增
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        [HttpGet("Create")]
        public async Task<IActionResult> Create()
        {
            await Task.CompletedTask;
            return View();
        }

        /// <summary>
        /// 队列列表-新增
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        [HttpPost("Create")]
        public async Task<IActionResult> Create([FromForm] EventbusGroupCreateRequest request)
        {
            var model = new EventbusGroup
            {
                Id = Guid.NewGuid().ToString("N"),
                GroupCode = request.GroupCode,
                GroupName = request.GroupName,
                Sort = request.Sort,
                Remark = request.Remark,
                CreatedBy = "1",
                CreatedName = "1",
                CreatedTime = DateTime.Now
            };
            var result = await _db.Insertable<EventbusGroup>(model).ExecuteCommandAsync();
            if (result <= 0)
            {
                ViewData["Error"] = "创建失败";
                return View();
            }
            return Redirect("Index");
        }


        /// <summary>
        /// 队列列表-编辑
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
            var model = await _db.Queryable<EventbusGroup>()
                .Where(x => x.Id == id)
                .FirstAsync();
            if (model == null)
            {
                return Redirect("Index");
            }
            if (model.IsBuiltIn == true)
            {
                TempData["Error"] = "默认队列不允许编辑";
                return Redirect("Index");
            }
            return View(model);
        }

        /// <summary>
        /// 队列列表-编辑
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        [HttpPost("Edit")]
        public async Task<IActionResult> Edit([FromForm] EventbusGroupEditRequest request)
        {
            if (string.IsNullOrEmpty(request.Id))
            {
                return Redirect("Index");
            }
            var model = await _db.Queryable<EventbusGroup>()
                .Where(x => x.Id == request.Id)
                .FirstAsync();
            if (model == null)
            {
                return Redirect("Index");
            }
            if (model.IsBuiltIn == true)
            {
                TempData["Error"] = "默认队列不允许编辑";
                return Redirect("Index");
            }
            if (string.IsNullOrEmpty(request.GroupCode))
            {
                ViewData["Error"] = "分组编码不能为空";
                return View(model);
            }
            if (string.IsNullOrEmpty(request.GroupName))
            {
                ViewData["Error"] = "分组名称不能为空";
                return View(model);
            }
            var isExists = await _db.Queryable<EventbusGroup>()
                .Where(x => x.GroupCode == request.GroupCode && x.Id != request.Id)
                .AnyAsync();
            if (isExists)
            {
                ViewData["Error"] = "分组编码已存在";
                return View(model);
            }
            model.GroupCode = request.GroupCode;
            model.GroupName = request.GroupName;
            model.Sort = request.Sort;
            model.Remark = request.Remark;
            var result = await _db.Updateable(model).ExecuteCommandAsync();
            if (result <= 0)
            {
                ViewData["Error"] = "保存失败";
                return View(model);
            }
            return Redirect("Index");
        }

        /// <summary>
        /// 队列列表-查看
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
            var model = await _db.Queryable<EventbusGroup>()
                .Where(x => x.Id == id)
                .FirstAsync();
            if (model == null)
            {
                return Redirect("Index");
            }
            return View(model);
        }

        /// <summary>
        /// 队列列表-删除
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        [HttpPost("Delete")]
        public async Task<IActionResult> Delete(string id)
        {
            var group = await _db.Queryable<EventbusGroup>()
                .Where(x => x.Id == id)
                .FirstAsync();
            if (group == null)
            {
                TempData["Error"] = "分组不存在";
                return Redirect("Index");
            }
            if (group.IsBuiltIn == true)
            {
                TempData["Error"] = "内置队列列表不允许删除";
                return Redirect("Index");
            }
            var result = await _db.Deleteable<EventbusGroup>(id).ExecuteCommandAsync();
            if (result <= 0)
            {
                ViewData["Error"] = "删除失败";
                return View();
            }
            return Redirect("Index");
        }
    }
}
