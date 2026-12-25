#nullable disable
using DotNetCore.EventBus.Dto;

namespace DotNetCore.EventBus.Dto
{
    public class EventMessageListPageResponse
    {
        public PaginationResponse<EventbusPublishMessageRecordResponse> Page { get; set; }
    }
}
