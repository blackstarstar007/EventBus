using DotNetCore.EventBus.Infrastructure.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DotNetCore.EventBus.Infrastructure.Redis
{
    /// <summary>
    /// Redis服务扩展
    /// </summary>
    public static class RedisExtension
    {
        public static IServiceCollection AddRedis(this IServiceCollection services, IConfiguration configuration = null)
        {
            var redisConnectionString = configuration["Redis:ConnectionString"] ?? throw new InvalidOperationException("Redis:ConnectionString配置不能为空");
            // 注册IConnectionMultiplexer为单例
            services.AddSingleton<IConnectionMultiplexer>(sp => ConnectionMultiplexer.Connect(redisConnectionString));
            services.AddSingleton<IRedisService, RedisService>();
            return services;
        }
    }
}
