using DotNetCore.EventBus.Infrastructure.Dto;

namespace DotNetCore.EventBus.Infrastructure.ViewModel
{
    public class EventMessageListViewModel
    {
        public PaginationViewModel<EventPublishMessageRecordResponse> Page { get; set; }
    }
}
