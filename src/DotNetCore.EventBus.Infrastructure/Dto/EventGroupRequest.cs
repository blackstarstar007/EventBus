using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DotNetCore.EventBus.Infrastructure.Dto
{
    public class EventGroupRequest : BasePaging
    {
        public string GroupCode { get; set; }

        public string GroupName { get; set; }
    }
}
