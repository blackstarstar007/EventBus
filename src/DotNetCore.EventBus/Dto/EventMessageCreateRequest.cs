#nullable disable
namespace DotNetCore.EventBus.Dto
{
    public class EventMessageCreateRequest
    {
        /// <summary>
        /// 发布应用ID（来自应用管理）
        /// </summary>
        public string ClientId { get; set; }

        /// <summary>
        /// 事件名称（来自注册事件）
        /// </summary>
        public string EventName { get; set; }

        /// <summary>
        /// 事件id，用于幂等处理，为空时自动生成
        /// </summary>
        public string EventId { get; set; }

        /// <summary>
        /// 业务标识（订单号、交易号等唯一特性字段）
        /// </summary>
        public string BizNo { get; set; }

        /// <summary>
        /// 事件消息业务json数据，默认取注册事件的事件参数示例
        /// </summary>
        public string EventData { get; set; }

        /// <summary>
        /// 备注
        /// </summary>
        public string Remark { get; set; }
    }
}
