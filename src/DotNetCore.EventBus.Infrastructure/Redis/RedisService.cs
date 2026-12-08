using DotNetCore.EventBus.Infrastructure.Cache;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace DotNetCore.EventBus.Infrastructure.Redis
{
    /// <summary>
    /// Redis服务接口
    /// </summary>
    /// <summary>
    /// Redis 服务同时承担缓存职责：已有的 GetAsync/SetAsync 即为缓存读写实现。
    /// </summary>
    public interface IRedisService : ICacheService
    {
        Task<T> GetAsync<T>(string key);
        Task SetAsync<T>(string key, T value, TimeSpan expiry);
        Task<bool> RemoveAsync(params string[] keys);
        Task<bool> ExistsAsync(string key);
        Task<long> IncrementAsync(string key);
        Task<bool> LockTakeAsync(string key, string value, TimeSpan expiry);
        Task<bool> LockReleaseAsync(string key, string value);
        IDatabase GetDatabase(int? db = null);
        IServer GetServer(string hostAndPort);
    }

    /// <summary>
    // Redis服务实现
    /// </summary>
    public class RedisService : IRedisService, IDisposable
    {
        private readonly IConnectionMultiplexer _connectionMultiplexer;
        private readonly ILogger<RedisService> _logger;
        private readonly string _keyPrefix;

        public RedisService(
            IConnectionMultiplexer connectionMultiplexer,
            ILogger<RedisService> logger,
            IConfiguration configuration)
        {
            _connectionMultiplexer = connectionMultiplexer;
            _logger = logger;
            _keyPrefix = configuration["Redis:KeyPrefix"] ?? string.Empty;
        }

        private string BuildKey(string key) => $"{_keyPrefix}{key}";

        public async Task<T> GetAsync<T>(string key)
        {
            try
            {
                var db = _connectionMultiplexer.GetDatabase();
                var value = await db.StringGetAsync(BuildKey(key));

                if (!value.HasValue)
                    return default;

                return JsonSerializer.Deserialize<T>(value);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Redis获取数据失败 Key: {Key}", key);
                return default;
            }
        }

        public async Task SetAsync<T>(string key, T value, TimeSpan expiry)
        {
            try
            {
                var db = _connectionMultiplexer.GetDatabase();
                var json = JsonSerializer.Serialize(value);

                await db.StringSetAsync(BuildKey(key), json, expiry);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Redis设置数据失败 Key: {Key}", key);
            }
        }

        public Task RemoveAsync(string key)
        {
            return RemoveAsync(new[] { key });
        }

        public async Task<bool> RemoveAsync(params string[] keys)
        {
            if (keys == null || keys.Length == 0)
                return false;

            try
            {
                var redisKeys = keys
                    .Where(x => !string.IsNullOrEmpty(x))
                    .Select(x => (RedisKey)BuildKey(x))
                    .Distinct()
                    .ToArray();
                if (redisKeys.Length == 0)
                    return false;

                var db = _connectionMultiplexer.GetDatabase();
                await db.KeyDeleteAsync(redisKeys, CommandFlags.FireAndForget);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Redis删除数据失败 Key: {Keys}", string.Join(",", keys));
                return false;
            }
        }

        public async Task<bool> ExistsAsync(string key)
        {
            try
            {
                var db = _connectionMultiplexer.GetDatabase();
                return await db.KeyExistsAsync(BuildKey(key));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Redis检查Key存在失败 Key: {Key}", key);
                return false;
            }
        }

        public async Task<long> IncrementAsync(string key)
        {
            try
            {
                var db = _connectionMultiplexer.GetDatabase();
                return await db.StringIncrementAsync(BuildKey(key));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Redis自增失败 Key: {Key}", key);
                return 0;
            }
        }

        public async Task<bool> LockTakeAsync(string key, string value, TimeSpan expiry)
        {
            try
            {
                var db = _connectionMultiplexer.GetDatabase();
                return await db.LockTakeAsync(BuildKey(key), value, expiry);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Redis获取锁失败 Key: {Key}", key);
                return false;
            }
        }

        public async Task<bool> LockReleaseAsync(string key, string value)
        {
            try
            {
                var db = _connectionMultiplexer.GetDatabase();
                return await db.LockReleaseAsync(BuildKey(key), value);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Redis释放锁失败 Key: {Key}", key);
                return false;
            }
        }

        public IDatabase GetDatabase(int? db = null)
        {
            return _connectionMultiplexer.GetDatabase(db ?? -1);
        }

        public IServer GetServer(string hostAndPort)
        {
            return _connectionMultiplexer.GetServer(hostAndPort);
        }

        public void Dispose()
        {
            _connectionMultiplexer?.Dispose();
        }
    }
}
