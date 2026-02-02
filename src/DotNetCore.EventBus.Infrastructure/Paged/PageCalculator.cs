using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DotNetCore.EventBus.Infrastructure.Paged
{
    public static class PageCalculator
    {
        public static int GetSkipCount(int pageIndex, int pageSize)
        {
            return (pageIndex - 1) * pageSize;
        }

        public static int GetIndexBySkipCount(int skipCount, int pageSize)
        {
            if (skipCount < 0 || pageSize <= 0)
            {
                return 0;
            }

            return skipCount / pageSize + 1;
        }
    }
}
