using DotNetCore.EventBus.Infrastructure.Dto;

namespace DotNetCore.EventBus.Infrastructure.ViewModel
{
    public class ApplicationViewModel
    {
        public PaginationViewModel<ApplicationResponse> Page { get; set; }
    }
}
