namespace DotNetCore.EventBus.Dashboard.Models
{
    /// <summary>
    /// 错误页面视图模型
    /// </summary>
    public class ErrorViewModel
    {
        /// <summary>
        /// 请求标识，便于排查问题
        /// </summary>
        public string? RequestId { get; set; }

        /// <summary>
        /// HTTP 状态码
        /// </summary>
        public int StatusCode { get; set; } = 500;

        /// <summary>
        /// 错误提示信息
        /// </summary>
        public string Message { get; set; } = "请求处理失败，请稍后重试或联系管理员。";

        /// <summary>
        /// 是否显示请求标识
        /// </summary>
        public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
    }
}