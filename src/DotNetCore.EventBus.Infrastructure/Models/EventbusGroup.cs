using SqlSugar;

namespace DotNetCore.EventBus.Infrastructure.Models
{
    ///<summary>
    /// 事件分组
    ///</summary>
    [SugarTable("eventbus_group")]
    [SugarIndex("idx_group_code", nameof(GroupCode), OrderByType.Asc, true)]
    public class EventbusGroup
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
        /// 分组名称
        /// </summary>
        [SugarColumn(ColumnName = "group_name", IsNullable = true, Length = 50)]
        public string GroupName { get; set; }

        /// <summary>
        /// 排序
        /// </summary>
        [SugarColumn(ColumnName = "sort", IsNullable = false)]
        public int Sort { get; set; }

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
        /// 是否运行中（落库的期望状态）
        /// </summary>
        [SugarColumn(ColumnName = "is_running", IsNullable = true)]
        public bool? IsRunning { get; set; }

        /// <summary>
        /// 是否内置事件分组（内置分组不允许删除，编码不允许修改）
        /// </summary>
        [SugarColumn(ColumnName = "is_built_in", IsNullable = true)]
        public bool? IsBuiltIn { get; set; }

        /// <summary>
        /// 备注
        /// </summary>
        [SugarColumn(ColumnName = "remark", IsNullable = true, ColumnDataType = "text")]
        public string Remark { get; set; }
    }
}
