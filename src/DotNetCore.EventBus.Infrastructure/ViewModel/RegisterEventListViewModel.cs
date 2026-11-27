using DotNetCore.EventBus.Infrastructure.Dto;
using DotNetCore.EventBus.Infrastructure.Paged;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DotNetCore.EventBus.Infrastructure.ViewModel
{
    public class RegisterEventListViewModel
    {
        public PaginationViewModel<QueryRegisterEventListResponse> Page { get; set; }
    }
}
