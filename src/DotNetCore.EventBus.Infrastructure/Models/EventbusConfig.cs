using SqlSugar;

namespace DotNetCore.EventBus.Infrastructure.Models;

/// <summary>
/// 事件总线配置
/// </summary>
[SugarTable("eventbus_config")]
public class EventbusConfig
{
    /// <summary>
    /// 主键编号
    /// </summary>
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true, ColumnName = "id")]
    public int Id { get; set; }

    /// <summary>
    /// Provider 类型：Default、Redis、Kafka
    /// </summary>
    [SugarColumn(ColumnName = "provider", Length = 50, DefaultValue = "Default")]
    public string Provider { get; set; } = "Default";

    /// <summary>
    /// 前缀标识
    /// </summary>
    [SugarColumn(ColumnName = "topic_prefix", Length = 100, IsNullable = true)]
    public string TopicPrefix { get; set; } = "dotnet_eventbus";

    /// <summary>
    /// 重试次数，默认3次
    /// </summary>
    [SugarColumn(ColumnName = "retry_count", DefaultValue = "3")]
    public int RetryCount { get; set; } = 3;

    /// <summary>
    /// 重试间隔，数据库里存 "5,10,30"，代码里转为数组
    /// </summary>
    [SugarColumn(ColumnName = "retry_interval", Length = 100, IsNullable = true)]
    public string RetryInterval { get; set; } = "5,10,30";

    /// <summary>
    /// Redis 配置（存储 JSON 字符串）
    /// </summary>
    [SugarColumn(ColumnName = "redis_config_json", IsNullable = true, ColumnDataType = "text")]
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
