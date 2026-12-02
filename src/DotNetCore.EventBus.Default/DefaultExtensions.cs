using DotNetCore.EventBus.Infrastructure.Abstractions;
using DotNetCore.EventBus.Infrastructure.Options;
using Microsoft.Extensions.DependencyInjection;

namespace DotNetCore.EventBus.Default;

public static class DefaultExtensions
{
    /// <summary>
    /// 注册 EventBus
    /// </summary>
    /// <param name="services"></param>
    /// <returns></returns>
    public static IServiceCollection AddDefaultEventBus(this IServiceCollection services, EventbusOptions options)
    {
        services.AddSingleton<IConsumerClient, DefaultConsumerClient>();
        return services;
    }
}
