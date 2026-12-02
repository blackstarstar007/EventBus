using DotNetCore.EventBus.Infrastructure.Dto;
using DotNetCore.EventBus.Infrastructure.Models;

namespace DotNetCore.EventBus.Infrastructure.ViewModel
{
    public class EventMessageDetailViewModel
    {
        public EventbusPublishMessageRecord Publish { get; set; }

        public PaginationViewModel<EventbusSubscribeMessageRecordResponse> Records { get; set; }
    }
}
