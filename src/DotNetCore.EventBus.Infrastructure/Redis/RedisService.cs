using StackExchange.Redis;

namespace DotNetCore.EventBus.Infrastructure.Redis
{
    /// <summary>
    /// Redis 服务接口：仅用于队列访问，不承担缓存职责
    /// </summary>
    public interface IRedisService
    {
        IDatabase GetDatabase(int? db = null);

        IServer GetServer(string hostAndPort);
    }

    /// <summary>
    /// Redis 服务实现
    /// </summary>
    public class RedisService : IRedisService, IDisposable
    {
        private readonly IConnectionMultiplexer _connectionMultiplexer;

        public RedisService(IConnectionMultiplexer connectionMultiplexer)
        {
            _connectionMultiplexer = connectionMultiplexer;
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
