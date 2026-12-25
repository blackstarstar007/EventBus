#nullable disable
namespace DotNetCore.EventBus.Dto;

/// <summary>
/// 系统配置展示模型（来源于 appsettings 的 EventBus 节点）
/// </summary>
public class SystemConfigResponse
{
    /// <summary>
    /// 队列模式（Default / Redis）
    /// </summary>
    public string Provider { get; set; }

    /// <summary>
    /// 系统前缀（表名前缀、队列 Key 前缀）
    /// </summary>
    public string Prefix { get; set; }

    /// <summary>
    /// 重试配置（分钟，逗号分隔）
    /// </summary>
    public string RetryIntervals { get; set; }

    /// <summary>
    /// 是否验证签名
    /// </summary>
    public bool ValidateSign { get; set; }

    /// <summary>
    /// Basic 认证登录名
    /// </summary>
    public string Username { get; set; }

    /// <summary>
    /// Basic 认证密码
    /// </summary>
    public string Password { get; set; }

    /// <summary>
    /// 显示名称
    /// </summary>
    public string DisplayName { get; set; }
}
