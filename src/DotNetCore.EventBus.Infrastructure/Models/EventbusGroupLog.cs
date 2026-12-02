using SqlSugar;

namespace DotNetCore.EventBus.Infrastructure.Models
{
    ///<summary>
    /// 分组消费运行日志
    ///</summary>
    [SugarTable("eventbus_group_log")]
    [SugarIndex("idx_group_code", nameof(GroupCode), OrderByType.Asc)]
    public class EventbusGroupLog
    {
        /// <summary>
        /// 主键编号
        /// </summary>
        [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsNullable = false, Length = 50)]
        public string Id { get; set; }

        /// <summary>
        /// 分组编码
        /// </summary>
        [SugarColumn(ColumnName = "group_code", IsNullable = true, Length = 50)]
        public string GroupCode { get; set; }

        /// <summary>
        /// 关联事件id
        /// </summary>
        [SugarColumn(ColumnName = "event_id", IsNullable = true, Length = 50)]
        public string EventId { get; set; }

        /// <summary>
        /// 日志级别（INFO/WARN/ERROR）
        /// </summary>
        [SugarColumn(ColumnName = "level", IsNullable = true, Length = 20)]
        public string Level { get; set; }

        /// <summary>
        /// 日志内容
        /// </summary>
        [SugarColumn(ColumnName = "message", IsNullable = true, ColumnDataType = "text")]
        public string Message { get; set; }

        /// <summary>
        /// 创建时间
        /// </summary>
        [SugarColumn(ColumnName = "created_time", IsNullable = true)]
        public DateTime? CreatedTime { get; set; }
    }
}
