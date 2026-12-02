namespace DotNetCore.EventBus.Infrastructure.Abstractions;

public interface IConsumerClient
{
    /// <summary>
    /// 拉取消息
    /// </summary>
    /// <param name="topics"></param>
    /// <param name="ct"></param>
    /// <returns></returns>
    Task<List<ConsumerResult>> Consume(List<string> topics, CancellationToken ct = default);

        /// <summary>
    /// 提交消息处理结果（确认消息已被处理，释放资源）
    /// </summary>
    /// <returns></returns>
    Task Commit(CancellationToken ct = default);
}
