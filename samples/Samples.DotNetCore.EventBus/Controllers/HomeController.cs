using DotNetCore.EventBus.Infrastructure.Dto;
using DotNetCore.EventBus.Infrastructure.Models;
using DotNetCore.EventBus.Infrastructure.Models.Enums;
using DotNetCore.EventBus.Infrastructure.ViewModel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Samples.DotNetCore.EventBus.Models;
using SqlSugar;
using System.Diagnostics;

namespace Samples.DotNetCore.EventBus.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly ISqlSugarClient _db;

        public HomeController(ILogger<HomeController> logger, ISqlSugarClient db)
        {
            _logger = logger;
            _db = db;
        }

        public async Task<IActionResult> Index()
        {
            var today = DateTime.Today;
            var totalGroups = await _db.Queryable<EventbusGroup>().CountAsync();
            var runningGroups = await _db.Queryable<EventbusGroup>()
                .Where(x => x.IsRunning == true)
                .CountAsync();
            var durations = await _db.Queryable<EventbusSubscribeMessageRecord>()
                .Where(x => x.ElapsedMs != null)
                .Select(x => x.ElapsedMs)
                .ToListAsync();

            var viewModel = new EventbusOverviewViewModel
            {
                TotalGroups = totalGroups,
                RunningGroups = runningGroups,
                StoppedGroups = totalGroups - runningGroups,
                AverageElapsedMs = durations.Count == 0 ? 0 : durations.Average(x => x ?? 0),
                TotalSubscribes = await _db.Queryable<EventbusSubscribeList>().CountAsync(),
                TotalRegisteredEvents = await _db.Queryable<EventbusRegisterList>().CountAsync(),
                TotalPublishMessages = await _db.Queryable<EventbusPublishMessageRecord>().CountAsync(),
                PendingConsumeMessages = await _db.Queryable<EventbusPublishMessageRecord>()
                    .Where(x => x.Status == (int)EventStatusEnums.Unprocessed)
                    .CountAsync(),
                TotalConsumeRecords = await _db.Queryable<EventbusSubscribeMessageRecord>().CountAsync(),
                SuccessConsume = await _db.Queryable<EventbusSubscribeMessageRecord>()
                    .Where(x => x.Status == (int)EventStatusEnums.Successed)
                    .CountAsync(),
                FailedConsume = await _db.Queryable<EventbusSubscribeMessageRecord>()
                    .Where(x => x.Status == (int)EventStatusEnums.Failed)
                    .CountAsync(),
            };

            // 失败最多的事件 TOP20（按事件编码分组）
            var failureGroups = await _db.Queryable<EventbusSubscribeMessageRecord>()
                .Where(x => x.Status == (int)EventStatusEnums.Failed)
                .GroupBy(x => x.EventCode)
                .Select(x => new TopFailureEventResponse
                {
                    EventCode = x.EventCode,
                    FailCount = SqlFunc.AggregateCount(x.Id),
                })
                .ToListAsync();
            var topFailures = failureGroups
                .OrderByDescending(x => x.FailCount)
                .Take(20)
                .ToList();
            await FillEventNamesAsync(topFailures, x => x.EventCode, (x, name) => x.EventName = name);
            viewModel.TopFailures = topFailures;

            // 消费执行耗时最长的 TOP20（按事件编码分组，取每个事件的最大耗时）
            var slowGroups = await _db.Queryable<EventbusSubscribeMessageRecord>()
                .Where(x => x.ElapsedMs != null)
                .GroupBy(x => x.EventCode)
                .Select(x => new
                {
                    EventCode = x.EventCode,
                    MaxElapsedMs = SqlFunc.AggregateMax(x.ElapsedMs),
                    TotalElapsedMs = SqlFunc.AggregateSum(x.ElapsedMs),
                    RecordCount = SqlFunc.AggregateCount(x.Id),
                })
                .ToListAsync();
            var topSlow = slowGroups
                .OrderByDescending(x => x.MaxElapsedMs)
                .Take(20)
                .Select(x => new TopSlowExecutionResponse
                {
                    EventCode = x.EventCode,
                    MaxElapsedMs = x.MaxElapsedMs,
                    AvgElapsedMs = x.RecordCount > 0 ? (double)(x.TotalElapsedMs ?? 0) / x.RecordCount : 0,
                    RecordCount = x.RecordCount,
                })
                .ToList();
            await FillEventNamesAsync(topSlow, x => x.EventCode, (x, name) => x.EventName = name);
            viewModel.TopSlowExecutions = topSlow;

            // 重试次数最多的 TOP20（按事件编码分组）
            var retryGroups = await _db.Queryable<EventbusPublishMessageRecord>()
                .Where(x => x.TryCount != null && x.TryCount > 0)
                .GroupBy(x => x.EventCode)
                .Select(x => new
                {
                    EventCode = x.EventCode,
                    TotalTryCount = SqlFunc.AggregateSum(x.TryCount),
                })
                .ToListAsync();
            var topRetries = retryGroups
                .OrderByDescending(x => x.TotalTryCount)
                .Take(20)
                .Select(x => new TopRetryEventResponse
                {
                    EventCode = x.EventCode,
                    RetryCount = x.TotalTryCount ?? 0,
                })
                .ToList();
            await FillEventNamesAsync(topRetries, x => x.EventCode, (x, name) => x.EventName = name);
            viewModel.TopRetries = topRetries;

            // 执行次数最多的 TOP20（按事件编码分组）
            var executionGroups = await _db.Queryable<EventbusSubscribeMessageRecord>()
                .GroupBy(x => x.EventCode)
                .Select(x => new TopExecutionEventResponse
                {
                    EventCode = x.EventCode,
                    ExecuteCount = SqlFunc.AggregateCount(x.Id),
                })
                .ToListAsync();
            var topExecutions = executionGroups
                .OrderByDescending(x => x.ExecuteCount)
                .Take(20)
                .ToList();
            await FillEventNamesAsync(topExecutions, x => x.EventCode, (x, name) => x.EventName = name);
            viewModel.TopExecutions = topExecutions;

            // 近7天生产/消费趋势
            for (var i = 6; i >= 0; i--)
            {
                var day = today.AddDays(-i);
                var next = day.AddDays(1);
                viewModel.ChartLabels.Add(day.ToString("MM-dd"));
                viewModel.PublishSeries.Add(await _db.Queryable<EventbusPublishMessageRecord>()
                    .Where(x => x.CreatedTime >= day && x.CreatedTime < next)
                    .CountAsync());
                viewModel.ConsumeSeries.Add(await _db.Queryable<EventbusSubscribeMessageRecord>()
                    .Where(x => x.CreatedTime >= day && x.CreatedTime < next)
                    .CountAsync());
            }

            return View(viewModel);
        }

        /// <summary>
        /// 为事件统计补充事件名称
        /// </summary>
        private async Task FillEventNamesAsync<T>(List<T> items, Func<T, string> getEventCode, Action<T, string> setEventName)
        {
            var codes = items
                .Select(getEventCode)
                .Where(x => !string.IsNullOrEmpty(x))
                .Distinct()
                .ToList();
            if (codes.Count == 0)
            {
                return;
            }

            var registers = await _db.Queryable<EventbusRegisterList>()
                .Where(x => codes.Contains(x.EventCode))
                .Select(x => new { x.EventCode, x.EventName })
                .ToListAsync();
            var nameMap = registers
                .Where(x => !string.IsNullOrEmpty(x.EventCode))
                .GroupBy(x => x.EventCode)
                .ToDictionary(g => g.Key, g => g.First().EventName);

            foreach (var item in items)
            {
                var code = getEventCode(item);
                if (!string.IsNullOrEmpty(code) && nameMap.TryGetValue(code, out var name))
                {
                    setEventName(item, name);
                }
            }
        }

        /*
        public IActionResult Privacy()
        {
            return View();
        }
        */

        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
