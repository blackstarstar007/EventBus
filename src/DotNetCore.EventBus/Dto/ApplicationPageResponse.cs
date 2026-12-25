#nullable disable
using DotNetCore.EventBus.Dto;

namespace DotNetCore.EventBus.Dto
{
    public class ApplicationPageResponse
    {
        public PaginationResponse<ApplicationResponse> Page { get; set; }
    }
}
