using SqlSugar;

namespace DotNetCore.EventBus.Infrastructure.Models;

 /// <summary>
    /// 应用列表
    /// </summary>
    [SugarTable("applications")]
    [SugarIndex("idx_client_id", nameof(ClientId), OrderByType.Asc, true)]
    public class Applications
    {
        /// <summary>
        /// 主键ID
        /// </summary>
        [SugarColumn(IsPrimaryKey = true, IsIdentity = true, ColumnName = "id")]
        public long Id { get; set; }

        /// <summary>
        /// 应用名称
        /// </summary>
        [SugarColumn(ColumnName = "app_name", Length = 100)]
        public string AppName { get; set; }

        /// <summary>
        /// 应用描述
        /// </summary>
        [SugarColumn(ColumnName = "app_description", IsNullable = true, Length = 500)]
        public string AppDescription { get; set; }

        /// <summary>
        /// 客户端ID
        /// </summary>
        [SugarColumn(ColumnName = "client_id", Length = 50)]
        public string ClientId { get; set; }

        /// <summary>
        /// 客户端密钥 (建议数据库中存储加密后的哈希值)
        /// </summary>
        [SugarColumn(ColumnName = "client_secret", Length = 100)]
        public string ClientSecret { get; set; }

        /// <summary>
        /// 应用状态 (0:禁用, 1:启用)
        /// </summary>
        [SugarColumn(ColumnName = "status", DefaultValue = "1")]
        public int Status { get; set; }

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
