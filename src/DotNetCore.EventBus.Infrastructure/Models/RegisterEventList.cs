using SqlSugar;

namespace DotNetCore.EventBus.Infrastructure.Models
{
    ///<summary>
    /// 注册事件列表
    ///</summary>
    [SugarTable("event_register_list")]
    [SugarIndex("idx_event_name", nameof(EventName), OrderByType.Asc, true)]
    [SugarIndex("idx_event_code", nameof(EventCode), OrderByType.Asc, true)]
    [SugarIndex("idx_group_code", nameof(GroupCode), OrderByType.Asc)]
    public class RegisterEventList
    {
        /// <summary>
        /// 主键编号
        /// </summary>
        [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsNullable = false, Length = 50)]
        public string Id { get; set; }

        /// <summary>
        /// 事件分组
        /// </summary>
        [SugarColumn(ColumnName = "group_code", IsNullable = true, Length = 50)]
        public string GroupCode { get; set; }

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
        /// 事件参数
        /// </summary>
        [SugarColumn(ColumnName = "event_params", IsNullable = true, Length = 200)]
        public string EventParams { get; set; }

        /// <summary>
        /// 事件分组名称
        /// </summary>
        [SugarColumn(ColumnName = "group_name", IsNullable = true, Length = 50)]
        public string GroupName { get; set; }

        /// <summary>
        /// 创建时间
        /// </summary>
        [SugarColumn(ColumnName = "created_time", IsNullable = true)]
        public DateTime? CreatedTime { get; set; }

        /// <summary>
        /// 扩展字段
        /// </summary>
        [SugarColumn(ColumnName = "extend", IsNullable = true, ColumnDataType = "text")]
        public string Extend { get; set; }
    }
}
