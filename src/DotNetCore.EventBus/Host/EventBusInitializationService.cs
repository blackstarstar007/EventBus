using Microsoft.Extensions.Hosting;

namespace DotNetCore.EventBus.Host;

/// <summary>
/// 启动时自动初始化事件总线数据库表结构
/// </summary>
public sealed class EventBusInitializationService : IHostedService
{
    private readonly MysqlInitialization _initialization;

    /// <summary>
    /// 构造函数
    /// </summary>
    /// <param name="initialization">数据库初始化组件</param>
    public EventBusInitializationService(MysqlInitialization initialization)
    {
        _initialization = initialization;
    }

    /// <inheritdoc />
    public Task StartAsync(CancellationToken cancellationToken)
    {
        return _initialization.InitializeAsync();
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
