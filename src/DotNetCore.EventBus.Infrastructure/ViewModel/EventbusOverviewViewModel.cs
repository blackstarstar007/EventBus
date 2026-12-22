using DotNetCore.EventBus.Infrastructure.Dto;

namespace DotNetCore.EventBus.Infrastructure.ViewModel;

/// <summary>
/// 事件总线总概览视图模型
/// </summary>
public class EventbusOverviewViewModel
{
    /// <summary>
    /// 分组总数
    /// </summary>
    public int TotalGroups { get; set; }

    /// <summary>
    /// 注册事件总数
    /// </summary>
    public int TotalRegisteredEvents { get; set; }

    /// <summary>
    /// 待消费消息总数（未处理的发布消息）
    /// </summary>
    public int PendingConsumeMessages { get; set; }

    /// <summary>
    /// 启动中的分组数量
    /// </summary>
    public int RunningGroups { get; set; }

    /// <summary>
    /// 已停止的分组数量
    /// </summary>
    public int StoppedGroups { get; set; }

    /// <summary>
    /// 消费消息平均耗时（毫秒）
    /// </summary>
    public double AverageElapsedMs { get; set; }

    /// <summary>
    /// 订阅总数
    /// </summary>
    public int TotalSubscribes { get; set; }

    /// <summary>
    /// 发布消息记录总数
    /// </summary>
    public int TotalPublishMessages { get; set; }

    /// <summary>
    /// 消费记录总数
    /// </summary>
    public int TotalConsumeRecords { get; set; }

    /// <summary>
    /// 成功消费数
    /// </summary>
    public int SuccessConsume { get; set; }

    /// <summary>
    /// 失败消费数
    /// </summary>
    public int FailedConsume { get; set; }

    /// <summary>
    /// 失败最多的事件 TOP20
    /// </summary>
    public List<TopFailureEventResponse> TopFailures { get; set; } = new();

    /// <summary>
    /// 消费执行耗时最长的记录 TOP20（按事件编码分组）
    /// </summary>
    public List<TopSlowExecutionResponse> TopSlowExecutions { get; set; } = new();

    /// <summary>
    /// 重试次数最多的事件 TOP20
    /// </summary>
    public List<TopRetryEventResponse> TopRetries { get; set; } = new();

    /// <summary>
    /// 执行次数最多的事件 TOP20
    /// </summary>
    public List<TopExecutionEventResponse> TopExecutions { get; set; } = new();

    /// <summary>
    /// 图表横轴（日期）
    /// </summary>
    public List<string> ChartLabels { get; set; } = new();

    /// <summary>
    /// 生产消息数（按天）
    /// </summary>
    public List<int> PublishSeries { get; set; } = new();

    /// <summary>
    /// 消费消息数（按天）
    /// </summary>
    public List<int> ConsumeSeries { get; set; } = new();
}
