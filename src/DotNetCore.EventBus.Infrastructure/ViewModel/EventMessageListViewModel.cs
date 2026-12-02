using DotNetCore.EventBus.Infrastructure.Dto;

namespace DotNetCore.EventBus.Infrastructure.ViewModel
{
    public class EventMessageListViewModel
    {
        public PaginationViewModel<EventbusPublishMessageRecordResponse> Page { get; set; }
    }
}
