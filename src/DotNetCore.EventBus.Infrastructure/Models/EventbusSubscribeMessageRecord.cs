using SqlSugar;

namespace DotNetCore.EventBus.Infrastructure.Models
{
    ///<summary>
    /// 事件消息订阅者执行记录表
    ///</summary>
    [SugarTable("eventbus_subscribe_message_record")]
    [SugarIndex("idx_event_id", new[] { nameof(EventId), nameof(EventName), nameof(CreatedTime) }, new[] { OrderByType.Asc, OrderByType.Asc, OrderByType.Asc }, false)]
    public class EventbusSubscribeMessageRecord
    {
        /// <summary>
        /// 主键编号
        /// </summary>
        [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsNullable = false, Length = 50)]
        public string Id { get; set; }

        /// <summary>
        /// 事件消息id
        /// </summary>
        [SugarColumn(ColumnName = "event_id", IsNullable = true, Length = 50)]
        public string EventId { get; set; }

        /// <summary>
        /// 事件编码
        /// </summary>
        [SugarColumn(ColumnName = "event_code", IsNullable = true, Length = 50)]
        public string EventCode { get; set; }

        /// <summary>
        /// 事件名称
        /// </summary>
        [SugarColumn(ColumnName = "event_name", IsNullable = true, Length = 50)]
        public string EventName { get; set; }

        /// <summary>
        /// 事件订阅者id
        /// </summary>
        [SugarColumn(ColumnName = "subscribe_id", IsNullable = true, Length = 50)]
        public string SubscribeId { get; set; }

        /// <summary>
        /// 订阅者应用id
        /// </summary>
        [SugarColumn(ColumnName = "subscribe_client_id", IsNullable = true, Length = 50)]
        public string SubscribeClientId { get; set; }

        /// <summary>
        /// 消息状态
        /// </summary>
        [SugarColumn(ColumnName = "status", IsNullable = true)]
        public int? Status { get; set; }

        /// <summary>
        /// 请求url
        /// </summary>
        [SugarColumn(ColumnName = "request_url", IsNullable = true, Length = 500)]
        public string RequestUrl { get; set; }

        /// <summary>
        /// 请求内容
        /// </summary>
        [SugarColumn(ColumnName = "request_content", IsNullable = true, ColumnDataType = "longtext")]
        public string RequestContent { get; set; }

        /// <summary>
        /// 响应状态
        /// </summary>
        [SugarColumn(ColumnName = "response_status", IsNullable = true)]
        public int? ResponseStatus { get; set; }

        /// <summary>
        /// 响应内容
        /// </summary>
        [SugarColumn(ColumnName = "response_content", IsNullable = true, ColumnDataType = "longtext")]
        public string ResponseContent { get; set; }

        /// <summary>
        /// 备注
        /// </summary>
        [SugarColumn(ColumnName = "remark", IsNullable = true, ColumnDataType = "longtext")]
        public string Remark { get; set; }

        /// <summary>
        /// 创建人id
        /// </summary>
        [SugarColumn(ColumnName = "created_by", IsNullable = true, Length = 20)]
        public string CreatedBy { get; set; }

        /// <summary>
        /// 创建人名称
        /// </summary>
        [SugarColumn(ColumnName = "created_name", IsNullable = true, Length = 20)]
        public string CreatedName { get; set; }

        /// <summary>
        /// 创建时间
        /// </summary>
        [SugarColumn(ColumnName = "created_time", IsNullable = true)]
        public DateTime? CreatedTime { get; set; }

        /// <summary>
        /// 消费执行耗时（毫秒）
        /// </summary>
        [SugarColumn(ColumnName = "elapsed_ms", IsNullable = true)]
        public long? ElapsedMs { get; set; }
    }
}
