using StackExchange.Redis;

namespace DotNetCore.EventBus.Infrastructure.Redis
{
    /// <summary>
    /// 未配置 Redis 时的空实现：默认数据库模式下用于满足依赖注入，
    /// 不做任何缓存/锁操作。
    /// </summary>
    public class NullRedisService : IRedisService
    {
        public Task<T> GetAsync<T>(string key)
        {
            return Task.FromResult(default(T));
        }

        public Task SetAsync<T>(string key, T value, TimeSpan expiry)
        {
            return Task.CompletedTask;
        }

        public Task RemoveAsync(string key)
        {
            return Task.CompletedTask;
        }

        public Task<bool> RemoveAsync(params string[] keys)
        {
            return Task.FromResult(false);
        }

        public Task<bool> ExistsAsync(string key)
        {
            return Task.FromResult(false);
        }

        public Task<long> IncrementAsync(string key)
        {
            return Task.FromResult(0L);
        }

        public Task<bool> LockTakeAsync(string key, string value, TimeSpan expiry)
        {
            return Task.FromResult(false);
        }

        public Task<bool> LockReleaseAsync(string key, string value)
        {
            return Task.FromResult(false);
        }

        public IDatabase GetDatabase(int? db = null)
        {
            throw new NotSupportedException("当前未配置 Redis，无法使用 Redis 队列");
        }

        public IServer GetServer(string hostAndPort)
        {
            throw new NotSupportedException("当前未配置 Redis，无法使用 Redis 队列");
        }
    }
}
