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
    /// 事件总线服务
    /// </summary>
    public class MonitorService : BackgroundService
    {
        private readonly TimeSpan _pollingDelay = TimeSpan.FromSeconds(1);
        private readonly ILogger<MonitorService> _logger;
        private readonly ISqlSugarClient _db;
        private readonly IProcessorFacotory _processorFacotory;

        private readonly EventbusOptions _eventbusOptions;
        private readonly IConsumerClient _consumerClient;
        private const string _serviceDesc = "【事件总线消费者服务】";

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="logger"></param>
        /// <param name="db"></param>
        /// <param name="consumerClient"></param>
        /// <param name="eventbusOptions"></param>
        public MonitorService(ILogger<MonitorService> logger, ISqlSugarClient db, IProcessorFacotory processorFacotory, IConsumerClient consumerClient, IOptions<EventbusOptions> eventbusOptions)
        {
            _logger = logger;
            _db = db;
            _processorFacotory = processorFacotory;
            _consumerClient = consumerClient;
            _eventbusOptions = eventbusOptions.Value;
        }

        /// <summary>
        /// 启动kafka消费监听
        /// </summary>
        /// <param name="stoppingToken"></param>
        /// <returns></returns>
        protected override async Task ExecuteAsync(CancellationToken ct)
        {
            _logger.LogInformation($"{_serviceDesc}，3s后开始执行");
            await Task.Delay(1000 * 3); // 5s后开始

            // 获取事件分组列表
            var groupList = await _db.Queryable<EventbusGroup>().ToListAsync();
            var registerEventList = await _db.Queryable<EventbusRegisterList>().ToListAsync();
            var prefix = _eventbusOptions.Prefix;

            // 多线程启动，开启多个Consumer实例，不同的Consumer实例之间，订阅不同的topic
            var numThreads = groupList.Count;
            var consumerTasks = new List<Task>();
            foreach (var group in groupList)
            {
                // 获取分组中对应的的topic列表
                var groupCode = group.GroupCode;
                var currTopicList = registerEventList
                    .Where(x => x.GroupCode == groupCode)
                    .Select(x => x.EventCode)
                    .ToList();
                if (currTopicList != null && currTopicList.Any())
                {
                    var task = Task.Run(async () =>
                    {
                        var process = await _processorFacotory.CreateDefaultAsync();
                        if (process == null)
                        {
                            _logger.LogInformation("【事件总线】，分组：{@groupCode}，未找到消息处理代理类", groupCode);
                            return;
                        }
                        while (true)
                        {
                            var consumerResults = await _consumerClient.Consume(currTopicList, ct);
                            if (consumerResults == null || !consumerResults.Any())
                            {
                                _logger.LogInformation("【事件总线】，分组：{@groupCode}，未拉取到消息", groupCode);
                                await Task.Delay(100, ct); 
                                continue;
                            }
                            foreach (var consumerResult in consumerResults)
                            {
                                var topic = consumerResult.Topic;
                                var message = consumerResult.Message; // Encoding.UTF8.GetString(consumerResult.Message.Value);
                                var processResult = await process.ProcessAsync(consumerResult.EventId, group.GroupCode, topic, message);
                                _logger.LogInformation("【事件总线】，分组：{@groupCode}，处理结果：{@processResult}", groupCode, processResult);
                                await _consumerClient.Commit();
                            }
                        }

                    });
                    consumerTasks.Add(task);
                    _logger.LogInformation($"{_serviceDesc}，分组：{groupCode}，启动成功");
                }
            }
            await Task.WhenAll(consumerTasks);

            _logger.LogInformation($"{_serviceDesc}，启动完毕。");

            await Task.Delay(1000 * 5, ct); // 每5s执行一次
        }

        /// <summary>
        /// 启动
        /// </summary>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public override async Task StartAsync(CancellationToken cancellationToken)
        {
            await base.StartAsync(cancellationToken);
        }
        /// <summary>
        /// 停止
        /// </summary>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            await base.StopAsync(cancellationToken);
        }
    }
}
