namespace DotNetCore.EventBus.Infrastructure.Dto
{
    public class ApplicationRequest : BasePaging
    {
        /// <summary>
        /// 应用ID
        /// </summary>
        public string ClientId { get; set; }

        /// <summary>
        /// 应用状态
        /// </summary>
        public int? Status { get; set; }
    }
}
