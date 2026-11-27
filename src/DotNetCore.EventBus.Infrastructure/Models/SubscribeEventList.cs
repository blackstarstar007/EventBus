using SqlSugar;

namespace DotNetCore.EventBus.Infrastructure.Models
{
    ///<summary>
    /// 订阅事件列表
    ///</summary>
    [SugarTable("event_subscribe_list")]
    [SugarIndex("idx_event_name", new[] { nameof(ClientId), nameof(EventName) }, new[] { OrderByType.Asc, OrderByType.Asc }, false)]
    public class SubscribeEventList
    {
        /// <summary>
        /// 主键编号
        /// </summary>
        [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsNullable = false, Length = 50)]
        public string Id { get; set; }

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
        /// 应用类别，0内部应用，1外部应用
        /// </summary>
        [SugarColumn(ColumnName = "client_type", IsNullable = true)]
        public int? ClientType { get; set; } = 1;

        /// <summary>
        /// 事件订阅应用id
        /// </summary>
        [SugarColumn(ColumnName = "client_id", IsNullable = true, Length = 50)]
        public string ClientId { get; set; }

        /// <summary>
        /// 事件订阅应用密钥
        /// </summary>
        [SugarColumn(ColumnName = "client_secret", IsNullable = true, Length = 50)]
        public string ClientSecret { get; set; }

        /// <summary>
        /// 认证方式，0：OAuth2，1：SignMd5
        /// </summary>
        [SugarColumn(ColumnName = "auth_type", IsNullable = true)]
        public int? AuthType { get; set; }

        /// <summary>
        /// 订阅应用获取token地址
        /// </summary>
        [SugarColumn(ColumnName = "token_url", IsNullable = true, Length = 500)]
        public string TokenUrl { get; set; }

        /// <summary>
        /// 订阅应用api地址
        /// </summary>
        [SugarColumn(ColumnName = "api_url", IsNullable = true, Length = 500)]
        public string ApiUrl { get; set; }

        /// <summary>
        /// token缓存时间单位：秒
        /// </summary>
        [SugarColumn(ColumnName = "token_cache_duration", IsNullable = true, Length = 18, DecimalDigits = 4)]
        public decimal? TokenCacheDuration { get; set; }

        /// <summary>
        /// api请求超时时间设置
        /// </summary>
        [SugarColumn(ColumnName = "api_timeout", IsNullable = true)]
        public int? ApiTimeout { get; set; }

        /// <summary>
        /// 是否验证token
        /// </summary>
        [SugarColumn(ColumnName = "is_valid_token", IsNullable = true)]
        public bool? IsValidToken { get; set; }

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

        /// <summary>
        /// 扩展字段
        /// </summary>
        [SugarColumn(ColumnName = "extend", IsNullable = true, ColumnDataType = "text")]
        public string Extend { get; set; }
    }
}
