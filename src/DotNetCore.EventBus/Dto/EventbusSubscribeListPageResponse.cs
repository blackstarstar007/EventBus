#nullable disable
using DotNetCore.EventBus.Dto;
using DotNetCore.EventBus.Infrastructure.Paged;

namespace DotNetCore.EventBus.Dto
{
    public class EventbusSubscribeListPageResponse
    {
        public PaginationResponse<QueryEventbusSubscribeListResponse> Page { get; set; }
    }
}
