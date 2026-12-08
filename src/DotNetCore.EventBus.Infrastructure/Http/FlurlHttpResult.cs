namespace DotNetCore.EventBus.Infrastructure.Http;

/// <summary>
/// HTTP 调用结果
/// </summary>
public class FlurlHttpResult
{
    /// <summary>
    /// 响应状态码
    /// </summary>
    public int StatusCode { get; set; }

    /// <summary>
    /// 响应内容
    /// </summary>
    public string Content { get; set; }
}
