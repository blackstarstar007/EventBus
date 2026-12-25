#nullable disable
namespace DotNetCore.EventBus.Dto;

/// <summary>
/// 注册事件-签名参数项
/// </summary>
public class EventbusRegisterSignParameterResponse
{
    /// <summary>
    /// 参数键（小写）
    /// </summary>
    public string Key { get; set; }

    /// <summary>
    /// 参数值
    /// </summary>
    public string Value { get; set; }
}
