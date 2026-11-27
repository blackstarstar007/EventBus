namespace DotNetCore.EventBus.Infrastructure.Dto
{
    public class ApplicationRequest : BasePaging
    {
        /// <summary>
        /// 应用名称
        /// </summary>
        public string AppName { get; set; }

        /// <summary>
        /// 客户端ID
        /// </summary>
        public string ClientId { get; set; }

        /// <summary>
        /// 应用状态
        /// </summary>
        public int? Status { get; set; }
    }
}
