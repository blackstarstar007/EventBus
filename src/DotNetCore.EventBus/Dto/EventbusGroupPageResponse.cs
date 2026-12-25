#nullable disable
using DotNetCore.EventBus.Dto;
using DotNetCore.EventBus.Infrastructure.Paged;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DotNetCore.EventBus.Dto
{
    public class EventbusGroupPageResponse
    {
        public PaginationResponse<EventbusGroupResponse> Page { get; set; }

    }
}
