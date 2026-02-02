using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DotNetCore.EventBus.Infrastructure.Paged
{
    public class Page<T> : PageParams
    {
        public IEnumerable<T> Items { get; set; } = new List<T>();

        public Page()
        {
        }

        public Page(int index, int size)
        {
            SetPage(index, size);
        }

        public Page(PageParams pageParameters)
        {
            if (pageParameters == null)
            {
                throw new ArgumentNullException("pageParameters");
            }

            SetPage(pageParameters.PageIndex, pageParameters.PageSize);
        }

        public Page(int index, int size, IEnumerable<T> items, int totalCount)
        {
            SetPage(index, size);
            SetPage(items, totalCount);
        }

        public Page(PageParams pageParameters, IEnumerable<T> items, int totalCount)
        {
            if (pageParameters == null)
            {
                throw new ArgumentNullException("pageParameters");
            }

            SetPage(pageParameters.PageIndex, pageParameters.PageSize);
            SetPage(items, totalCount);
        }

        public int GetSkipCount()
        {
            return PageCalculator.GetSkipCount(PageIndex, PageSize);
        }

        public void SetPage(int index, int size, IEnumerable<T> items, int totalCount)
        {
            SetPage(index, size);
            SetPage(items, totalCount);
        }

        public void SetPage(PageParams pageParameters, IEnumerable<T> items, int totalCount)
        {
            SetPage(pageParameters);
            SetPage(items, totalCount);
        }

        public void SetPage(int index, int size)
        {
            PageIndex = index;
            PageSize = size;
        }

        public void SetPage(PageParams pageParameters)
        {
            SetPage(pageParameters.PageIndex, pageParameters.PageSize);
        }

        public void SetPage(IEnumerable<T> items, int totalCount)
        {
            if (items == null)
            {
                Items = new List<T>();
            }
            else
            {
                Items = items;
            }

            TotalCount = totalCount;
        }

        public Page<TNewItem> ReplaceItems<TNewItem>(IEnumerable<TNewItem> newItems)
        {
            return new Page<TNewItem>(PageIndex, PageSize, newItems, TotalCount);
        }
    }
}
