using DotNetCore.EventBus.Default;
using DotNetCore.EventBus.Host;
using DotNetCore.EventBus.Infrastructure.Abstractions;
using DotNetCore.EventBus.Infrastructure.Http;
using DotNetCore.EventBus.Infrastructure.Options;
using DotNetCore.EventBus.Infrastructure.Redis;
using DotNetCore.EventBus.Infrastructure.Sqlsugar;
using DotNetCore.EventBus.Redis;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DotNetCore.EventBus
{
    public static class ServiceCollectionExtensions
    {
        /// <summary>
        /// 注册 EventBus
        /// </summary>
        /// <param name="services"></param>
        /// <returns></returns>
        public static IServiceCollection AddEventBus(this IServiceCollection services, IConfiguration configuration)
        {
            services.Configure<EventbusOptions>(configuration.GetSection("EventBus"));
            // redis：配置了 Redis 连接串才注册真实实现，默认数据库模式可无 Redis 运行
            if (!string.IsNullOrWhiteSpace(configuration["Redis:ConnectionString"]))
            {
                services.AddRedis(configuration);
            }
            else
            {
                services.AddSingleton<IRedisService, NullRedisService>();
            }
            // db
            services.AddSqlsugar(configuration);
            // http
            services.AddHttpClient();
            services.AddFlurlHttpClient();
            
            // services.AddSingleton<KafkaConsumerClient>();
            // services.AddSingleton<KafkaProduceClient>();
            services.AddSingleton<MysqlInitialization>();
            // 监听消息
            services.AddMonitorService();


            var options = configuration.GetSection("EventBus").Get<EventbusOptions>();
            if (options == null)
            {
                throw new ArgumentNullException("EventBus配置不能为空");
            }
            
            // 必须将发布者和消费者注册为单例或作用域（视具体实现而定）
            switch (options.Provider.ToLower())
            {
                case "redis":
                    if (string.IsNullOrWhiteSpace(configuration["Redis:ConnectionString"]))
                    {
                        throw new InvalidOperationException("Redis 队列模式需要配置 Redis:ConnectionString");
                    }
                    services.AddSingleton<IQueueProducer, RedisQueueProducer>();
                    services.AddSingleton<IQueueConsumer, RedisQueueConsumer>();
                    break;
                case "kafka":
                    //services.AddKafkaEventBus(options); // 扩展方法在 Kafka 项目中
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
