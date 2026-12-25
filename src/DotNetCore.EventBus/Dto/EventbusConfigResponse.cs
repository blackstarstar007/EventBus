#nullable disable
namespace DotNetCore.EventBus.Dto;

/// <summary>
/// 事件总线配置列表响应
/// </summary>
public class EventbusConfigResponse
{
    public int Id { get; set; }

    /// <summary>
    /// Provider 类型
    /// </summary>
    public string Provider { get; set; }

    /// <summary>
    /// 前缀标识
    /// </summary>
    public string TopicPrefix { get; set; }

    /// <summary>
    /// 重试次数
    /// </summary>
    public int RetryCount { get; set; }

    /// <summary>
    /// 重试间隔
    /// </summary>
    public string RetryInterval { get; set; }

    /// <summary>
    /// Redis 配置
    /// </summary>
    public string RedisConfigJson { get; set; }

    /// <summary>
    /// 创建人名称
    /// </summary>
    public string CreatedName { get; set; }

    /// <summary>
    /// 创建时间
    /// </summary>
    public DateTime? CreatedTime { get; set; }

    /// <summary>
    /// 修改人名称
    /// </summary>
    public string ModifiedName { get; set; }

    /// <summary>
    /// 修改时间
    /// </summary>
    public DateTime? ModifiedTime { get; set; }
}
