#nullable disable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DotNetCore.EventBus.Dto
{
    public class EventbusGroupRequest : BasePagingRequest
    {
        public string GroupCode { get; set; }

        public string GroupName { get; set; }
    }
}
