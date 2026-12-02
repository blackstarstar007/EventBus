using System.Collections.Concurrent;
using DotNetCore.EventBus.Host.Processor;
using DotNetCore.EventBus.Infrastructure.Abstractions;
using DotNetCore.EventBus.Infrastructure.Models;
using DotNetCore.EventBus.Infrastructure.Options;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SqlSugar;

namespace GroupOrder.EventBus.Worker.Host
{
    /// <summary>
    /// 单个分组的消费者句柄：持有取消源与运行任务
    /// </summary>
    internal sealed class GroupConsumerHandle
    {
        public string GroupCode { get; init; }
        public string TopicSignature { get; init; }   // topic 列表签名，用于检测变化
        public CancellationTokenSource Cts { get; init; }
        public Task RunningTask { get; init; }
    }

    public class MonitorService : BackgroundService
    {
        private readonly TimeSpan _pollingDelay = TimeSpan.FromSeconds(1);
        private readonly TimeSpan _refreshInterval = TimeSpan.FromSeconds(10); // 分组刷新间隔，可配置
        private readonly ILogger<MonitorService> _logger;
        private readonly ISqlSugarClient _db;
        private readonly IProcessorFacotory _processorFacotory;
        private readonly EventbusOptions _eventbusOptions;
        private readonly IConsumerClient _consumerClient;
        private const string _serviceDesc = "【事件总线消费者服务】";

        // 分组任务注册表：groupCode -> 句柄
        private readonly ConcurrentDictionary<string, GroupConsumerHandle> _handles = new();

        public MonitorService(
            ILogger<MonitorService> logger,
            ISqlSugarClient db,
            IProcessorFacotory processorFacotory,
            IConsumerClient consumerClient,
            IOptions<EventbusOptions> eventbusOptions)
        {
            _logger = logger;
            _db = db;
            _processorFacotory = processorFacotory;
            _consumerClient = consumerClient;
            _eventbusOptions = eventbusOptions.Value;
        }

        protected override async Task ExecuteAsync(CancellationToken ct)
        {
            _logger.LogInformation($"{_serviceDesc}，3s后开始执行");
            await Task.Delay(3000, ct);

            // 主对账循环：定期刷新分组，增删消费任务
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
            await StopAllAsync();
        }

        /// <summary>
        /// 对账：根据数据库中的分组与当前运行中的任务，做增、删、改
        /// </summary>
        private async Task ReconcileGroupsAsync(CancellationToken ct)
        {
            var groupList = await _db.Queryable<EventbusGroup>().ToListAsync(ct);
            var registerEventList = await _db.Queryable<EventbusRegisterList>().ToListAsync(ct);

            // 计算期望的分组 -> topic 映射
            var expected = new Dictionary<string, List<string>>();
            foreach (var group in groupList)
            {
                var topics = registerEventList
                    .Where(x => x.GroupCode == group.GroupCode)
                    .Select(x => x.EventCode)
                    .Distinct()
                    .OrderBy(x => x)
                    .ToList();
                if (topics.Count > 0)
                    expected[group.GroupCode] = topics;
            }

            // 1) 新增或变更（topic 列表变化）的分组：重启任务
            foreach (var (groupCode, topics) in expected)
            {
                var signature = string.Join(",", topics);
                if (_handles.TryGetValue(groupCode, out var existing))
                {
                    if (existing.TopicSignature == signature)
                        continue; // 无变化

                    _logger.LogInformation($"{_serviceDesc}，分组：{groupCode}，topic 列表变化，重启消费任务");
                    await StopHandleAsync(existing);
                    _handles.TryRemove(groupCode, out _);
                }

                var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                var handle = new GroupConsumerHandle
                {
                    GroupCode = groupCode,
                    TopicSignature = signature,
                    Cts = cts,
                    RunningTask = Task.Run(() => RunGroupConsumerAsync(groupCode, topics, cts.Token), ct)
                };
                _handles[groupCode] = handle;
                _logger.LogInformation($"{_serviceDesc}，分组：{groupCode}，启动成功");
            }

            // 2) 已移除的分组：停止任务
            foreach (var groupCode in _handles.Keys.ToList())
            {
                if (expected.ContainsKey(groupCode)) continue;

                if (_handles.TryRemove(groupCode, out var handle))
                {
                    _logger.LogInformation($"{_serviceDesc}，分组：{groupCode}，已从数据库移除，停止消费任务");
                    await StopHandleAsync(handle);
                }
            }
        }

        /// <summary>
        /// 单个分组的消费循环（可取消）
        /// </summary>
        private async Task RunGroupConsumerAsync(string groupCode, List<string> topics, CancellationToken ct)
        {
            var process = await _processorFacotory.CreateDefaultAsync();
            if (process == null)
            {
                _logger.LogWarning($"{_serviceDesc}，分组：{groupCode}，未找到消息处理代理类");
                return;
            }

            while (!ct.IsCancellationRequested)
            {
                try
                {
                    var consumerResults = await _consumerClient.Consume(topics, ct);
                    if (consumerResults == null || !consumerResults.Any())
                    {
                        await Task.Delay(100, ct);
                        continue;
                    }

                    foreach (var consumerResult in consumerResults)
                    {
                        if (ct.IsCancellationRequested) break;

                        var topic = consumerResult.Topic;
                        var message = consumerResult.Message;
                        var processResult = await process.ProcessAsync(consumerResult.EventId, groupCode, topic, message);
                        _logger.LogInformation($"{_serviceDesc}，分组：{groupCode}，处理结果：{processResult}", groupCode, processResult);
                        await _consumerClient.Commit();
                    }
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    _logger.LogInformation($"{_serviceDesc}，分组：{groupCode}，消费任务取消");
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"{_serviceDesc}，分组：{groupCode}，消费异常");
                    try { await Task.Delay(1000, ct); } catch { break; }
                }
            }

            _logger.LogInformation($"{_serviceDesc}，分组：{groupCode}，消费任务已退出");
        }

        private static async Task StopHandleAsync(GroupConsumerHandle handle)
        {
            try { handle.Cts.Cancel(); } catch { }
            try { await handle.RunningTask; } catch { }
            handle.Cts.Dispose();
        }

        private async Task StopAllAsync()
        {
            foreach (var handle in _handles.Values)
                await StopHandleAsync(handle);
            _handles.Clear();
        }
    }
}
