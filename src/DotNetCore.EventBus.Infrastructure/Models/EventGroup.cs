using DotNetCore.EventBus.Infrastructure.Options;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DotNetCore.EventBus.Infrastructure.Models
{
    /// <summary>
    /// 事件分组
    /// </summary>
    [SugarTable($"dotnet_eventbus_event_group")]
    public class EventGroup
    {
        /// <summary>
        /// 主键编号
        /// </summary>           
        [SugarColumn(IsPrimaryKey = true, ColumnName = "id")]
        public string Id { get; set; }

        /// <summary>
        /// 分组名称
        /// </summary>           
        [SugarColumn(ColumnName = "group_code")]
        public string GroupCode { get; set; }

        /// <summary>
        /// 分组名称
        /// </summary>           
        [SugarColumn(ColumnName = "group_name")]
        public string GroupName { get; set; }

        /// <summary>
        /// 排序
        /// </summary>
        [SugarColumn(ColumnName = "sort")]
        public int Sort { get; set; }

        /// <summary>
        /// 创建人id
        /// </summary>           
        [SugarColumn(ColumnName = "created_by")]
        public string CreatedBy { get; set; }

        /// <summary>
        /// 创建人名称
        /// </summary>           
        [SugarColumn(ColumnName = "created_name")]
        public string CreatedName { get; set; }

        /// <summary>
        /// 创建时间
        /// </summary>           
        [SugarColumn(ColumnName = "created_time")]
        public DateTime? CreatedTime { get; set; }

        /// <summary>
        /// 备注
        /// </summary>
        [SugarColumn(ColumnName = "remark")]
        public string Remark { get; set; }
    }
}
