using DotNetCore.EventBus.Host.Processor;
using GroupOrder.EventBus.Worker.Host;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DotNetCore.EventBus.Host;

    public static class MonitorServiceExtensions
    {
    /// <summary>
    /// ע���������
    /// </summary>
    /// <param name="service"></param>
    /// <param name="configuration"></param>
    /// <returns></returns>
        public static IServiceCollection AddMonitorService(this IServiceCollection service)
        {
            service.AddSingleton<IGroupConsumerManager, GroupConsumerManager>();
            service.AddSingleton<IRetryPolicy, RetryPolicy>();
            service.AddHostedService<MonitorService>();
            service.AddHostedService<RetryDispatchService>();
            // service.AddHostedService<MonitorCompensateService>();
            service.AddSingleton<IProcessorFacotory, DefaultProcessorFacotory>();
            service.AddSingleton<IProcessor, DefaultProcessor>();
            return service;
        }
    }
