#nullable disable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DotNetCore.EventBus.Dto
{
    public class EventbusRegisterListEditRequest
    {
        /// <summary>
        /// 主键编号
        /// </summary>
        public string Id { get; set; }

        /// <summary>
        /// 事件编码
        /// </summary>
        public string EventCode { get; set; }

        /// <summary>
        /// 事件名称
        /// </summary>
        public string EventName { get; set; }

        /// <summary>
        /// 事件参数
        /// </summary>
        public string EventParams { get; set; }

        /// <summary>
        /// 队列编码
        /// </summary>
        public string GroupCode { get; set; }

        /// <summary>
        /// 队列名称
        /// </summary>
        public string GroupName { get; set; }
    }
}
