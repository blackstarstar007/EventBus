using SqlSugar;

namespace DotNetCore.EventBus.Infrastructure.Models
{
    ///<summary>
    /// 事件发布消息记录
    ///</summary>
    [SugarTable("eventbus_publish_message_record")]
    [SugarIndex("idx_event_id", nameof(EventId), OrderByType.Asc, true)]
    [SugarIndex("idx_event_name", new[] { nameof(EventName), nameof(CreatedTime) }, new[] { OrderByType.Asc, OrderByType.Asc }, false)]
    public class EventbusPublishMessageRecord
    {
        /// <summary>
        /// 主键编号
        /// </summary>
        [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsNullable = false, Length = 50)]
        public string Id { get; set; }

        /// <summary>
        /// 发布事件消息应用id
        /// </summary>
        [SugarColumn(ColumnName = "client_id", IsNullable = true, Length = 50)]
        public string ClientId { get; set; }

        /// <summary>
        /// 业务标识（订单号、业务编码字段）
        /// </summary>
        [SugarColumn(ColumnName = "biz_no", IsNullable = true, Length = 50)]
        public string BizNo { get; set; }

        /// <summary>
        /// 事件id
        /// </summary>
        [SugarColumn(ColumnName = "event_id", IsNullable = true, Length = 50)]
        public string EventId { get; set; }

        /// <summary>
        /// 版本号
        /// </summary>
        [SugarColumn(ColumnName = "version", IsNullable = true, Length = 50)]
        public string Version { get; set; }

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
        /// 事件分组编码
        /// </summary>
        [SugarColumn(ColumnName = "group_code", IsNullable = true, Length = 50)]
        public string GroupCode { get; set; }

        /// <summary>
        /// 事件分组名称
        /// </summary>
        [SugarColumn(ColumnName = "group_name", IsNullable = true, Length = 50)]
        public string GroupName { get; set; }

        /// <summary>
        /// 事件消息业务json数据
        /// </summary>
        [SugarColumn(ColumnName = "event_data", IsNullable = true, ColumnDataType = "text")]
        public string EventData { get; set; }

        /// <summary>
        /// 消息状态
        /// </summary>
        [SugarColumn(ColumnName = "status", IsNullable = true)]
        public int? Status { get; set; }

        /// <summary>
        /// 已重试次数（首次处理及处理成功均为 0，每发起一次重试 +1）
        /// </summary>
        [SugarColumn(ColumnName = "try_count", IsNullable = true)]
        public int? TryCount { get; set; } = 0;

        /// <summary>
        /// 消息认领令牌（多实例消费时用于原子认领）
        /// </summary>
        [SugarColumn(ColumnName = "claim_token", IsNullable = true, Length = 50)]
        public string ClaimToken { get; set; }

        /// <summary>
        /// 认领过期时间，超时后其他实例可重新认领
        /// </summary>
        [SugarColumn(ColumnName = "claim_expire_time", IsNullable = true)]
        public DateTime? ClaimExpireTime { get; set; }

        /// <summary>
        /// 备注
        /// </summary>
        [SugarColumn(ColumnName = "remark", IsNullable = true, ColumnDataType = "text")]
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
        /// 执行完成时间
        /// </summary>
        [SugarColumn(ColumnName = "processed_time", IsNullable = true)]
        public DateTime? ProcessedTime { get; set; }

        /// <summary>
        /// 下次重试时间（为空表示无需重试）
        /// </summary>
        [SugarColumn(ColumnName = "next_retry_time", IsNullable = true)]
        public DateTime? NextRetryTime { get; set; }

    }
}
