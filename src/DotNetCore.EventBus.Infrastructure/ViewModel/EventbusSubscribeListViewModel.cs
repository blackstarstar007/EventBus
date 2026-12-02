using DotNetCore.EventBus.Infrastructure.Dto;
using DotNetCore.EventBus.Infrastructure.Paged;

namespace DotNetCore.EventBus.Infrastructure.ViewModel
{
    public class EventbusSubscribeListViewModel
    {
        public PaginationViewModel<QueryEventbusSubscribeListResponse> Page { get; set; }
    }
}
