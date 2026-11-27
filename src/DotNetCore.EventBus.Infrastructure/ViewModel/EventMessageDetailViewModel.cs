using DotNetCore.EventBus.Infrastructure.Dto;
using DotNetCore.EventBus.Infrastructure.Models;

namespace DotNetCore.EventBus.Infrastructure.ViewModel
{
    public class EventMessageDetailViewModel
    {
        public EventPublishMessageRecord Publish { get; set; }

        public PaginationViewModel<EventSubscribeMessageRecordResponse> Records { get; set; }
    }
}
