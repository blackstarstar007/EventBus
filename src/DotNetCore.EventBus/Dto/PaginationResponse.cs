#nullable disable
using DotNetCore.EventBus.Infrastructure.Paged;

namespace DotNetCore.EventBus.Dto
{
    /// <summary>
    /// 分页视图模型
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public class PaginationResponse<T> : Page<T>
    {
        public PaginationResponse(int index, int size, IEnumerable<T> items, int totalCount) : base(index, size, items, totalCount) 
        {
            
        }

    }
}
