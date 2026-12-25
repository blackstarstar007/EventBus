using DotNetCore.EventBus.Default;
using DotNetCore.EventBus.Host;
using DotNetCore.EventBus.Infrastructure.Abstractions;
using DotNetCore.EventBus.IServices;
using DotNetCore.EventBus.Infrastructure.Cache;
using DotNetCore.EventBus.Infrastructure.Http;
using DotNetCore.EventBus.Infrastructure.Options;
using DotNetCore.EventBus.Infrastructure.Redis;
using DotNetCore.EventBus.Infrastructure.Sqlsugar;
using DotNetCore.EventBus.Kafka;
using DotNetCore.EventBus.Redis;
using DotNetCore.EventBus.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DotNetCore.EventBus
{
    public static class EventBusExtensions
    {
        /// <summary>
        /// 注册 EventBus
        /// </summary>
        /// <param name="services"></param>
        /// <returns></returns>
        public static IServiceCollection AddEventBus(this IServiceCollection services, IConfiguration configuration)
        {
            // 注册时只需要 Provider 决定队列实现，直接读配置即可；
            // 其余选项由 Configure 注入 IOptions<EventbusOptions>，避免重复绑定。
            var provider = configuration["EventBus:Provider"];
            if (string.IsNullOrWhiteSpace(provider))
            {
                provider = "Default";
            }
            services.Configure<EventbusOptions>(configuration.GetSection("EventBus"));
            // 数据库组件
            services.AddSqlsugar(configuration);
            // http组件
            services.AddHttpClient();
            services.AddFlurlHttpClient();
            // 缓存组件
            services.AddSingleton<ICacheService, MemoryCacheService>();
            // 初始化
            services.AddSingleton<MysqlInitialization>();
            services.AddHostedService<EventBusInitializationService>();
            // 事件发布服务
            services.AddScoped<IEventPublishService, EventPublishService>();
            // 应用服务
            services.AddScoped<IApplicationService, ApplicationService>();
            services.AddScoped<IEventGroupService, EventGroupService>();
            services.AddScoped<IEventRegisterService, EventRegisterService>();
            services.AddScoped<IEventSubscribeService, EventSubscribeService>();
            services.AddScoped<IEventMessageService, EventMessageService>();
            services.AddScoped<IHomeService, HomeService>();
            services.AddScoped<IEventBusOpenApiService, EventBusOpenApiService>();
            // 监听消息
            services.AddEventBusHostServices();

            // 必须将发布者和消费者注册为单例或作用域（视具体实现而定）
            switch (provider.ToLowerInvariant())
            {
                case "redis":
                    // redis：配置了连接串才注册，默认数据库模式不需要 Redis 服务
                    if (string.IsNullOrWhiteSpace(configuration["Redis:ConnectionString"]))
                    {
                        throw new InvalidOperationException("Redis 队列模式需要配置 Redis:ConnectionString");
                    }
                    services.AddRedis(configuration);
                    services.AddSingleton<IQueueProducer, RedisQueueProducer>();
                    services.AddSingleton<IQueueConsumer, RedisQueueConsumer>();
                    break;
                case "kafka":
                    var kafkaSection = configuration.GetSection("Kafka");
                    var kafkaOptions = kafkaSection.Get<KafkaOptions>();
                    if (kafkaOptions == null || string.IsNullOrWhiteSpace(kafkaOptions.BootstrapServers))
                    {
                        throw new InvalidOperationException("Kafka 队列模式需要配置 Kafka:BootstrapServers");
                    }
                    KafkaClientConfigBuilder.Validate(kafkaOptions);
                    services.Configure<KafkaOptions>(kafkaSection);
                    services.AddSingleton<IKafkaTopicAdmin, KafkaTopicAdmin>();
                    services.AddSingleton<IQueueProducer, KafkaQueueProducer>();
                    services.AddSingleton<IQueueConsumer, KafkaQueueConsumer>();
                    break;
                case "default":
                default:
                    services.AddSingleton<IQueueProducer, DefaultQueueProducer>();
                    services.AddSingleton<IQueueConsumer, DefaultQueueConsumer>();
                    break;
            }

            return services;
        }
    }
}
