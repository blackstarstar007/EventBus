#nullable disable
namespace DotNetCore.EventBus.Dto;

/// <summary>
/// 注册事件-参数签名结果
/// </summary>
public class EventbusRegisterSignResponse
{
    /// <summary>
    /// 事件名称
    /// </summary>
    public string EventName { get; set; }

    /// <summary>
    /// 事件编码
    /// </summary>
    public string EventCode { get; set; }

    /// <summary>
    /// 请求参数原文
    /// </summary>
    public string Raw { get; set; }

    /// <summary>
    /// 按键名排序后的参数列表
    /// </summary>
    public List<EventbusRegisterSignParameterResponse> Parameters { get; set; } = new();

    /// <summary>
    /// 排序后拼接的参数字符串
    /// </summary>
    public string Concat { get; set; }

    /// <summary>
    /// 应用密钥
    /// </summary>
    public string Secret { get; set; }

    /// <summary>
    /// 待签名原文（参数字符串 + 应用密钥）
    /// </summary>
    public string SignData { get; set; }

    /// <summary>
    /// MD5 签名结果
    /// </summary>
    public string Sign { get; set; }
}
