namespace DotNetCore.EventBus.Infrastructure.Abstractions;

public interface IConsumerClient
{
    /// <summary>
    /// 启动消费者（开始监听/拉取消息）
    /// </summary>
    Task StartAsync(CancellationToken cancellationToken = default);
    
    /// <summary>
    /// 停止消费者（优雅关闭，释放连接）
    /// </summary>
    Task StopAsync(CancellationToken cancellationToken = default);

        /// <summary>
    /// 拉取消息
    /// </summary>
    /// <param name="topics"></param>
    /// <param name="num"></param>
    /// <param name="ct"></param>
    /// <returns></returns>
    Task<List<ConsumerResult>> Consume(List<string> topics, int num, CancellationToken ct = default);

        /// <summary>
    /// 提交消息处理结果（确认消息已被处理，释放资源）
    /// </summary>
    /// <returns></returns>
    Task Commit(CancellationToken ct = default);
}
