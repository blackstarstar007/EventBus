using DotNetCore.EventBus.Infrastructure.Dto;
using DotNetCore.EventBus.Infrastructure.Paged;

namespace DotNetCore.EventBus.Infrastructure.ViewModel
{
    public class SubscribeEventListViewModel
    {
        public PaginationViewModel<QuerySubscribeEventListResponse> Page { get; set; }
    }
}
