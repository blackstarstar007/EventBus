using DotNetCore.EventBus.Host;
using DotNetCore.EventBus.Infrastructure.Http;
using DotNetCore.EventBus.Infrastructure.Kafka;
using DotNetCore.EventBus.Infrastructure.Options;
using DotNetCore.EventBus.Infrastructure.Redis;
using DotNetCore.EventBus.Infrastructure.Sqlsugar;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MySql.Data.MySqlClient;
using StackExchange.Redis;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DotNetCore.EventBus
{
    public static class ServiceCollectionExtensions
    {
        /// <summary>
        /// 注册 EventBus
        /// </summary>
        /// <param name="services"></param>
        /// <returns></returns>
        public static IServiceCollection AddEventBus(this IServiceCollection services, IConfiguration configuration, Action<EventbusOptions> setupAction)
        {
            services.Configure<MySqlOptions>(configuration.GetSection("Mysql"));
            services.Configure<EventbusOptions>(configuration.GetSection("EventBus"));
            // redis
            services.AddRedis(configuration);
            // db
            services.AddSqlsugar(configuration);
            // http
            services.AddHttpClient();
            services.AddFlurlHttpClient();
            
            services.AddSingleton<KafkaConsumerClient>();
            services.AddSingleton<KafkaProduceClient>();
            services.AddSingleton<MysqlInitialization>();
            // 监听消息
            services.AddMonitorService();
            return services;
        }
    }
}
