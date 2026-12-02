using SqlSugar;

namespace DotNetCore.EventBus.Infrastructure.Models;

[SugarTable("eventbus_configs")]
public class EventbusConfig
{
    /// <summary>
    /// 自增id
    /// </summary>
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true, ColumnName = "id")]
    public int Id { get; set; } = 1;
    /// <summary>
    /// 队列提供者
    /// </summary>
    public string Provider { get; set; } = "Default";
    public string TopicPrefix { get; set; } = "dotnet_eventbus";
    /// <summary>
    /// 重试次数
    /// </summary>
    public int RetryCount { get; set; } = 3;
    
    // 数据库里存 "5,10,30"，代码里转为数组
    public string RetryInterval { get; set; } = "5,10,30"; 
    
    // 存储 JSON 字符串
    public string RedisConfigJson { get; set; }

     #region 审计字段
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
        /// 修改人id
        /// </summary>
        [SugarColumn(ColumnName = "modified_by", IsNullable = true, Length = 20)]
        public string ModifiedBy { get; set; }

        /// <summary>
        /// 修改人名称
        /// </summary>
        [SugarColumn(ColumnName = "modified_name", IsNullable = true, Length = 20)]
        public string ModifiedName { get; set; }

        /// <summary>
        /// 修改时间
        /// </summary>
        [SugarColumn(ColumnName = "modified_time", IsNullable = true)]
        public DateTime? ModifiedTime { get; set; }

        /// <summary>
        /// 备注
        /// </summary>
        [SugarColumn(ColumnName = "remark", IsNullable = true, ColumnDataType = "text")]
        public string Remark { get; set; }
        #endregion
}
