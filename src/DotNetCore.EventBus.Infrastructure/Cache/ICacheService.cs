namespace DotNetCore.EventBus.Infrastructure.Cache;

/// <summary>
/// 统一缓存接口：默认事件分组模式使用内存实现，Redis 队列模式使用 Redis 实现。
/// 调用方只依赖此接口，不关心底层存储介质。
/// </summary>
public interface ICacheService
{
    Task<T> GetAsync<T>(string key);

    Task SetAsync<T>(string key, T value, TimeSpan expiry);

    Task RemoveAsync(string key);
}
