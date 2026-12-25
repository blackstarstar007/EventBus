#nullable disable
using DotNetCore.EventBus.Dto;
using DotNetCore.EventBus.Infrastructure.Models;

namespace DotNetCore.EventBus.Dto
{
    public class EventMessageDetailResponse
    {
        public EventbusPublishMessageRecord Publish { get; set; }

        public PaginationResponse<EventbusSubscribeMessageRecordResponse> Records { get; set; }
    }
}
