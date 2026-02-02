using DotNetCore.EventBus.Infrastructure.Paged;

namespace DotNetCore.EventBus.Infrastructure.ViewModel
{
    /// <summary>
    /// 分页视图模型
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public class PaginationViewModel<T> : Page<T>
    {
        public PaginationViewModel(int index, int size, IEnumerable<T> items, int totalCount) : base(index, size, items, totalCount) 
        {
            
        }

    }
}
