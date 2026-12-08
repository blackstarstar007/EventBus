using DotNetCore.EventBus.Host.Processor;
using GroupOrder.EventBus.Worker.Host;
using Microsoft.Extensions.DependencyInjection;

namespace DotNetCore.EventBus.Host;

/// <summary>
/// 事件总线宿主服务注册
/// </summary>
public static class EventBusHostServiceExtensions
{
    public static IServiceCollection AddEventBusHostServices(this IServiceCollection service)
    {
        service.AddSingleton<IGroupConsumerManager, GroupConsumerManager>();
        service.AddSingleton<IRetryPolicy, RetryPolicy>();
        service.AddHostedService<GroupConsumerReconcileService>();
        service.AddHostedService<RetryDispatchService>();
        // service.AddHostedService<MonitorCompensateService>();
        service.AddSingleton<IProcessorFacotory, DefaultProcessorFacotory>();
        service.AddSingleton<IProcessor, DefaultProcessor>();
        return service;
    }
}
