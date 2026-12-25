namespace DotNetCore.EventBus.Infrastructure.Options
{
    /// <summary>
    /// 登录认证配置
    /// </summary>
    public class AuthOptions
    {
        public const string SectionName = "EventBus";

        /// <summary>
        /// 登录用户名
        /// </summary>
        public string Username { get; set; }

        /// <summary>
        /// 登录密码
        /// </summary>
        public string Password { get; set; }

        /// <summary>
        /// 显示名称
        /// </summary>
        public string DisplayName { get; set; }
    }
}
