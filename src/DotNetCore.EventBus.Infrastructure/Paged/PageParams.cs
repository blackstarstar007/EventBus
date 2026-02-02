using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DotNetCore.EventBus.Infrastructure.Paged
{
    public class PageParams
    {
        [DefaultValue(1)]
        public int PageIndex { get; set; } = 1;


        [DefaultValue(10)]
        public int PageSize { get; set; } = 10;

        public int TotalCount { get; set; }


        public PageParams GetPageParams()
        {
            return this;
        }

        public string CurrentSort { get; set; }

        public string CurrentFilter { get; set; }

        public bool HasPreviousPage { get; set; }

        public bool HasNextPage { get; set; }

        public string Controller { get; set; }
        public string Action { get; set; }
        public string Area { get; set; }
        public string RouteValues { get; set; }

        public bool ShowPageInfo { get; set; } = true;
        public string PageInfoFormat { get; set; } = "显示第 {0} 到 {1} 条，共 {2} 条记录";

        public int MaxPageLinks { get; set; } = 10; // 最多显示多少页码链接
    }
}
