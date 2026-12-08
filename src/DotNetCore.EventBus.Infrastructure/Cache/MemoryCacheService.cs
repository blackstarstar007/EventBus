using System.Collections.Concurrent;

namespace DotNetCore.EventBus.Infrastructure.Cache;

/// <summary>
/// 进程内缓存，默认（数据库）队列模式使用
/// </summary>
public class MemoryCacheService : ICacheService
{
    private sealed class CacheItem
    {
        public object Value { get; set; }
        public DateTime ExpiresAt { get; set; }
    }

    private readonly ConcurrentDictionary<string, CacheItem> _items = new();

    public Task<T> GetAsync<T>(string key)
    {
        if (string.IsNullOrWhiteSpace(key) || !_items.TryGetValue(key, out var item))
        {
            return Task.FromResult(default(T));
        }
        if (item.ExpiresAt <= DateTime.Now)
        {
            _items.TryRemove(key, out _);
            return Task.FromResult(default(T));
        }
        return Task.FromResult(item.Value is T typed ? typed : default);
    }

    public Task SetAsync<T>(string key, T value, TimeSpan expiry)
    {
        if (string.IsNullOrWhiteSpace(key) || value is null)
        {
            return Task.CompletedTask;
        }
        _items[key] = new CacheItem
        {
            Value = value,
            ExpiresAt = DateTime.Now.Add(expiry),
        };
        return Task.CompletedTask;
    }

    public Task RemoveAsync(string key)
    {
        if (!string.IsNullOrWhiteSpace(key))
        {
            _items.TryRemove(key, out _);
        }
        return Task.CompletedTask;
    }
}
