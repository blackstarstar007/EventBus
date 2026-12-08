using DotNetCore.EventBus.Infrastructure.Models;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SqlSugar;

namespace GroupOrder.EventBus.Worker.Host
{
    /// <summary>
    /// 分组消费对账服务：分组消费为手动启动，
    /// 此处只对“正在运行”的分组做对账，保证分组/订阅事件变化时能动态重启。
    /// </summary>
    public class GroupConsumerReconcileService : BackgroundService
    {
        private readonly TimeSpan _refreshInterval = TimeSpan.FromSeconds(10); // 分组刷新间隔，可配置
        private readonly ILogger<GroupConsumerReconcileService> _logger;
        private readonly ISqlSugarClient _db;
        private readonly IGroupConsumerManager _groupConsumerManager;
        private const string _serviceDesc = "【事件总线消费者服务】";

        public GroupConsumerReconcileService(
            ILogger<GroupConsumerReconcileService> logger,
            ISqlSugarClient db,
            IGroupConsumerManager groupConsumerManager)
        {
            _logger = logger;
            _db = db;
            _groupConsumerManager = groupConsumerManager;
        }

        protected override async Task ExecuteAsync(CancellationToken ct)
        {
            _logger.LogInformation($"{_serviceDesc}，3s后开始执行");
            await Task.Delay(3000, ct);

            // 主对账循环：仅维护已手动启动的分组
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    await ReconcileGroupsAsync(ct);
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"{_serviceDesc}，分组对账异常");
                }

                await Task.Delay(_refreshInterval, ct);
            }

            // 退出前停止所有分组任务
            await _groupConsumerManager.StopAllAsync();
        }

        /// <summary>
        /// 对账：以数据库落库的分组运行状态为准
        /// 期望运行的分组确保在本机运行，期望停止的分组停止本机任务，topic 变化时重启
        /// </summary>
        private async Task ReconcileGroupsAsync(CancellationToken ct)
        {
            var groupList = await _db.Queryable<EventbusGroup>().ToListAsync(ct);
            var registerEventList = await _db.Queryable<EventbusRegisterList>().ToListAsync(ct);
            var groupCodes = groupList.Select(x => x.GroupCode).ToHashSet();

            foreach (var group in groupList)
            {
                var topics = registerEventList
                    .Where(x => x.GroupCode == group.GroupCode)
                    .Select(x => x.EventCode)
                    .Distinct()
                    .OrderBy(x => x)
                    .ToList();

                if (group.IsRunning == true)
                {
                    if (topics.Count == 0)
                    {
                        if (_groupConsumerManager.IsRunning(group.GroupCode))
                        {
                            await _groupConsumerManager.StopAsync(group.GroupCode);
                        }
                        group.IsRunning = false;
                        await _db.Updateable(group)
                            .UpdateColumns(x => new { x.IsRunning })
                            .ExecuteCommandAsync(ct);
                        _logger.LogInformation($"{_serviceDesc}，分组：{group.GroupCode}，无注册事件，已自动停止");
                        continue;
                    }

                    await _groupConsumerManager.EnsureTopicsAsync(group.GroupCode, topics);
                }
                else
                {
                    if (_groupConsumerManager.IsRunning(group.GroupCode))
                    {
                        _logger.LogInformation($"{_serviceDesc}，分组：{group.GroupCode}，期望状态为停止，停止消费任务");
                        await _groupConsumerManager.StopAsync(group.GroupCode);
                    }
                }
            }

            // 本机正在运行但已从数据库移除的分组
            foreach (var groupCode in _groupConsumerManager.RunningGroups())
            {
                if (!groupCodes.Contains(groupCode))
                {
                    _logger.LogInformation($"{_serviceDesc}，分组：{groupCode}，已从数据库移除，停止消费任务");
                    await _groupConsumerManager.StopAsync(groupCode);
                }
            }
        }
    }
}
