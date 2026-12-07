namespace DotNetCore.EventBus.Infrastructure.Abstractions;

public interface IQueueConsumer
{
    /// <summary>
    /// 拉取消息
    /// </summary>
    /// <param name="groupCode">分组编码</param>
    /// <param name="topics">事件编码列表</param>
    /// <param name="ct"></param>
    /// <returns></returns>
    Task<List<ConsumerResult>> Consume(string groupCode, List<string> topics, CancellationToken ct = default);

    /// <summary>
    /// 提交消息处理结果（确认消息已被处理，释放资源）
    /// </summary>
    /// <param name="groupCode">分组编码</param>
    /// <param name="result">已处理的消息</param>
    /// <param name="ct"></param>
    /// <returns></returns>
    Task Commit(string groupCode, ConsumerResult result, CancellationToken ct = default);
}
