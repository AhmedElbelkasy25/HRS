using HRS.Application.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace HRS.Application.Paging
{
    /// <summary>
    /// Turns an ordered query into one page of rows inside the database: a count query plus
    /// a Skip/Take query, so the application never loads a whole table to show ten rows.
    /// The caller orders the query first, because Skip/Take needs a stable order.
    /// </summary>
    public static class PagingExtensions
    {
        public const int DefaultPageSize = 10;

        public static async Task<PagedResultVm<T>> ToPagedResultAsync<T>(this IQueryable<T> query, int page, int pageSize)
        {
            var size = pageSize > 0 ? pageSize : DefaultPageSize;
            var currentPage = page < 1 ? 1 : page;

            var totalCount = await query.CountAsync();

            List<T> items = [];

            if (totalCount > 0)
            {
                items = await query
                    .Skip((currentPage - 1) * size)
                    .Take(size)
                    .ToListAsync();
            }

            return new PagedResultVm<T>
            {
                Items = items,
                Page = currentPage,
                PageSize = size,
                TotalCount = totalCount
            };
        }
    }
}
