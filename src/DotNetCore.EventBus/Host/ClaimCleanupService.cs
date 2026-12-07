using DotNetCore.EventBus.Infrastructure.Models;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SqlSugar;

namespace GroupOrder.EventBus.Worker.Host
{
    /// <summary>
    /// 清理过期的消息认领：将 claim_token/claim_expire_time 重置为空。
    /// 过期认领即使不清空也能被重新认领，此处清理主要用于回收展示/数据。
    /// </summary>
    public class ClaimCleanupService : BackgroundService
    {
        private readonly ILogger<ClaimCleanupService> _logger;
        private readonly ISqlSugarClient _db;
        private static readonly TimeSpan _interval = TimeSpan.FromMinutes(1);
        private const string _serviceDesc = "【事件总线消费者服务】";

        public ClaimCleanupService(ILogger<ClaimCleanupService> logger, ISqlSugarClient db)
        {
            _logger = logger;
            _db = db;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(_interval, stoppingToken);
                    var now = DateTime.Now;
                    var affected = await _db.CopyNew().Updateable<EventbusPublishMessageRecord>()
                        .SetColumns(x => x.ClaimToken == "")
                        .SetColumns(x => x.ClaimExpireTime == null)
                        .Where(x => x.ClaimExpireTime != null && x.ClaimExpireTime < now)
                        .ExecuteCommandAsync(stoppingToken);
                    if (affected > 0)
                    {
                        _logger.LogInformation($"{_serviceDesc}，清理过期消息认领 {affected} 条");
                    }
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"{_serviceDesc}，清理过期消息认领异常");
                }
            }
        }
    }
}
