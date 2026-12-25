#nullable disable
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DotNetCore.EventBus.Dto
{
    public class EventbusGroupResponse
    {
        /// <summary>
        /// 主键编号
        /// </summary>           
        public string Id { get; set; }

        /// <summary>
        /// 分组名称
        /// </summary>           
        public string GroupCode { get; set; }

        /// <summary>
        /// 分组名称
        /// </summary>           
        public string GroupName { get; set; }

        /// <summary>
        /// 排序
        /// </summary>
        public int Sort { get; set; }

        /// <summary>
        /// 创建人id
        /// </summary>           
        public string CreatedBy { get; set; }

        /// <summary>
        /// 创建人名称
        /// </summary>           
        public string CreatedName { get; set; }

        /// <summary>
        /// 创建时间
        /// </summary>           
        public DateTime? CreatedTime { get; set; }

        /// <summary>
        /// 消费是否正在运行（运行时状态，非数据库字段）
        /// </summary>
        public bool IsRunning { get; set; }

        /// <summary>
        /// 是否内置事件分组（内置分组不允许删除）
        /// </summary>
        public bool IsBuiltIn { get; set; }
    }
}
