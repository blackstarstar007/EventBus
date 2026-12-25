namespace DotNetCore.EventBus
{
    /// <summary>
    /// 事件总线管理后台集成配置
    /// </summary>
    public class DashboardOptions
    {
        /// <summary>
        /// 管理后台访问路径前缀，例如 /my-eventbus；为空或 "/" 时挂载到根路径
        /// </summary>
        public string PathMatch { get; set; } = "/eventbus";
    }
}
