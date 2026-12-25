using System.Collections.Concurrent;
using DotNetCore.EventBus.Host.Processor;
using DotNetCore.EventBus.Infrastructure.Abstractions;
using DotNetCore.EventBus.Infrastructure.IdGenerate;
using DotNetCore.EventBus.Infrastructure.Models;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SqlSugar;

namespace GroupOrder.EventBus.Worker.Host
{
    /// <summary>
    /// 分组消费者管理器：负责手动启动/停止分组消费，并维护运行状态与运行日志
    /// </summary>
    public interface IGroupConsumerManager
    {
        /// <summary>
        /// 指定分组在本机是否正在运行
        /// </summary>
        bool IsRunning(string groupCode);

        /// <summary>
        /// 获取当前在本机正在运行的分组
        /// </summary>
        IReadOnlyCollection<string> RunningGroups();

        /// <summary>
        /// 启动分组消费
        /// </summary>
        Task<(bool Ok, string Message)> StartAsync(string groupCode, List<string> topics);

        /// <summary>
        /// 停止分组消费
        /// </summary>
        Task<(bool Ok, string Message)> StopAsync(string groupCode);

        /// <summary>
        /// 确保运行中的分组使用最新的 topic 列表（topic 变化时自动重启，未运行时启动）
        /// </summary>
        Task EnsureTopicsAsync(string groupCode, List<string> topics);

        /// <summary>
        /// 获取分组运行日志（来自数据库，按时间升序）
        /// </summary>
        IReadOnlyList<EventbusGroupLog> GetLogs(string groupCode, int take = 200);

        /// <summary>
        /// 停止所有分组消费
        /// </summary>
        Task StopAllAsync();
    }

    /// <summary>
    /// 单个分组的消费者句柄：持有取消源与运行任务
    /// </summary>
    internal sealed class GroupConsumerHandle
    {
        public string GroupCode { get; init; } = string.Empty;
        public string TopicSignature { get; init; } = string.Empty;
        public DateTime StartedAt { get; init; }
        public CancellationTokenSource Cts { get; init; } = null!;
        public Task RunningTask { get; init; } = Task.CompletedTask;
    }

    /// <summary>
    /// 分组消费者管理器实现
    /// </summary>
    public sealed class GroupConsumerManager : IGroupConsumerManager
    {
        private const string _serviceDesc = "【事件总线消费者服务】";

        private readonly ILogger<GroupConsumerManager> _logger;
        private readonly IProcessorFacotory _processorFacotory;
        private readonly IQueueConsumer _consumerClient;
        private readonly ISqlSugarClient _db;
        private readonly CancellationToken _appStopping;
        private readonly SemaphoreSlim _sync = new(1, 1);

        private readonly ConcurrentDictionary<string, GroupConsumerHandle> _handles = new();

        public GroupConsumerManager(
            ILogger<GroupConsumerManager> logger,
            IProcessorFacotory processorFacotory,
            IQueueConsumer consumerClient,
            ISqlSugarClient db,
            IHostApplicationLifetime lifetime)
        {
            _logger = logger;
            _processorFacotory = processorFacotory;
            _consumerClient = consumerClient;
            _db = db;
            _appStopping = lifetime.ApplicationStopping;
        }

        public bool IsRunning(string groupCode)
        {
            return !string.IsNullOrEmpty(groupCode) && _handles.ContainsKey(groupCode);
        }

        public IReadOnlyCollection<string> RunningGroups()
        {
            return _handles.Keys.ToList();
        }

        public async Task<(bool Ok, string Message)> StartAsync(string groupCode, List<string> topics)
        {
            await _sync.WaitAsync();
            try
            {
                return await StartCoreAsync(groupCode, topics);
            }
            finally
            {
                _sync.Release();
            }
        }

        public async Task<(bool Ok, string Message)> StopAsync(string groupCode)
        {
            await _sync.WaitAsync();
            try
            {
                return await StopCoreAsync(groupCode);
            }
            finally
            {
                _sync.Release();
            }
        }

        public async Task EnsureTopicsAsync(string groupCode, List<string> topics)
        {
            await _sync.WaitAsync();
            try
            {
                if (!_handles.TryGetValue(groupCode, out var existing))
                {
                    await StartCoreAsync(groupCode, topics);
                    return;
                }
                var normalized = NormalizeTopics(topics);
                var signature = string.Join(",", normalized);
                if (existing.TopicSignature == signature)
                {
                    return;
                }
                AddLog(groupCode, "INFO", $"订阅事件发生变化，重启消费，新topic列表：{signature}");
                await StopCoreAsync(groupCode);
                await StartCoreAsync(groupCode, normalized);
            }
            finally
            {
                _sync.Release();
            }
        }

        public IReadOnlyList<EventbusGroupLog> GetLogs(string groupCode, int take = 200)
        {
            if (string.IsNullOrEmpty(groupCode))
            {
                return Array.Empty<EventbusGroupLog>();
            }
            if (take <= 0)
            {
                take = 200;
            }
            var list = _db.Queryable<EventbusGroupLog>()
                .Where(x => x.GroupCode == groupCode)
                .OrderByDescending(x => x.CreatedTime)
                .Take(take)
                .ToList();
            list.Reverse();
            return list;
        }

        public async Task StopAllAsync()
        {
            await _sync.WaitAsync();
            try
            {
                foreach (var groupCode in _handles.Keys.ToList())
                {
                    await StopCoreAsync(groupCode);
                }
            }
            finally
            {
                _sync.Release();
            }
        }

        private async Task<(bool Ok, string Message)> StartCoreAsync(string groupCode, List<string> topics)
        {
            if (string.IsNullOrWhiteSpace(groupCode))
            {
                return (false, "分组编码不能为空");
            }
            var normalized = NormalizeTopics(topics);
            if (normalized.Count == 0)
            {
                return (false, "该分组下没有可消费的注册事件");
            }
            var signature = string.Join(",", normalized);

            if (_handles.TryGetValue(groupCode, out var existing))
            {
                if (existing.TopicSignature == signature)
                {
                    return (true, "该分组已在运行中");
                }
                await StopCoreAsync(groupCode);
            }

            var cts = CancellationTokenSource.CreateLinkedTokenSource(_appStopping);
            var handle = new GroupConsumerHandle
            {
                GroupCode = groupCode,
                TopicSignature = signature,
                StartedAt = DateTime.Now,
                Cts = cts,
                RunningTask = Task.Run(() => RunGroupConsumerAsync(groupCode, normalized, cts.Token)),
            };
            _handles[groupCode] = handle;
            AddLog(groupCode, "INFO", $"消费已启动，topic列表：{signature}");
            _logger.LogInformation($"{_serviceDesc}，分组：{groupCode}，启动成功");
            return (true, "启动成功");
        }

        private async Task<(bool Ok, string Message)> StopCoreAsync(string groupCode)
        {
            if (!_handles.TryRemove(groupCode, out var handle))
            {
                return (false, "该分组未在运行");
            }
            AddLog(groupCode, "INFO", "消费已停止");
            _logger.LogInformation($"{_serviceDesc}，分组：{groupCode}，停止消费任务");
            await StopHandleAsync(handle);
            return (true, "已停止");
        }

        /// <summary>
        /// 单个分组的消费循环（可取消）
        /// </summary>
        private async Task RunGroupConsumerAsync(string groupCode, List<string> topics, CancellationToken ct)
        {
            IProcessor process;
            try
            {
                process = await _processorFacotory.CreateDefaultAsync();
            }
            catch (Exception ex)
            {
                AddLog(groupCode, "ERROR", $"创建消息处理器失败：{ex.Message}");
                _logger.LogError(ex, $"{_serviceDesc}，分组：{groupCode}，创建消息处理器失败");
                return;
            }
            if (process == null)
            {
                AddLog(groupCode, "WARN", "未找到消息处理代理类，消费退出");
                return;
            }

            AddLog(groupCode, "INFO", "消费循环已进入");
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    var consumerResults = await _consumerClient.Consume(groupCode, topics, ct);
                    if (consumerResults == null || consumerResults.Count == 0)
                    {
                        await Task.Delay(200, ct);
                        continue;
                    }

                    foreach (var consumerResult in consumerResults)
                    {
                        if (ct.IsCancellationRequested) break;

                        try
                        {
                            var processResult = await process.ProcessAsync(consumerResult.EventId, groupCode, consumerResult.Topic, consumerResult.Message);
                            AddLog(groupCode, processResult ? "INFO" : "WARN",
                                $"处理事件：{consumerResult.Topic}（{consumerResult.EventId}），结果：{processResult}",
                                consumerResult.EventId);
                            await _consumerClient.Commit(groupCode, consumerResult, ct);
                        }
                        catch (Exception ex)
                        {
                            AddLog(groupCode, "ERROR", $"处理事件异常：{consumerResult.Topic}（{consumerResult.EventId}），{ex.Message}", consumerResult.EventId);
                            _logger.LogError(ex, $"{_serviceDesc}，分组：{groupCode}，处理事件异常");
                        }
                    }
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    AddLog(groupCode, "ERROR", $"消费异常：{ex.Message}");
                    _logger.LogError(ex, $"{_serviceDesc}，分组：{groupCode}，消费异常");
                    try { await Task.Delay(1000, ct); } catch { break; }
                }
            }

            AddLog(groupCode, "INFO", "消费循环已退出");
            _logger.LogInformation($"{_serviceDesc}，分组：{groupCode}，消费任务已退出");
        }

        private static async Task StopHandleAsync(GroupConsumerHandle handle)
        {
            try { handle.Cts.Cancel(); } catch { }
            try { await handle.RunningTask; } catch { }
            handle.Cts.Dispose();
        }

        private static List<string> NormalizeTopics(IEnumerable<string> topics)
        {
            if (topics == null) return new List<string>();
            return topics
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim())
                .Distinct()
                .OrderBy(x => x)
                .ToList();
        }

        private void AddLog(string groupCode, string level, string message, string eventId = null!)
        {
            var entity = new EventbusGroupLog
            {
                Id = IdGenerateExtension.NewSequentialGuid(),
                GroupCode = groupCode,
                EventId = eventId,
                Level = level,
                Message = message,
                CreatedTime = DateTime.Now,
            };
            _ = PersistLogAsync(entity);

            if (level == "ERROR")
            {
                _logger.LogError($"{_serviceDesc}，分组：{groupCode}，{message}");
            }
            else if (level == "WARN")
            {
                _logger.LogWarning($"{_serviceDesc}，分组：{groupCode}，{message}");
            }
            else
            {
                _logger.LogInformation($"{_serviceDesc}，分组：{groupCode}，{message}");
            }
        }

        private async Task PersistLogAsync(EventbusGroupLog entity)
        {
            try
            {
                await _db.CopyNew().Insertable(entity).ExecuteCommandAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{_serviceDesc}，分组：{entity.GroupCode}，写入分组日志失败");
            }
        }
    }
}
