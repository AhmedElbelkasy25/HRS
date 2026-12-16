namespace HRS.Application.ViewModels
{
    public class PagedResultVm<T>
    {
        public List<T> Items { get; set; } = [];
        public int Page { get; set; } = 1;
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
        public int TotalPages => PageSize <= 0 ? 1 : (int)Math.Ceiling(TotalCount / (double)PageSize);

        /// <summary>
        /// Slices rows that only exist in memory. Used where the rows are calculated in
        /// C# before they can be paged (the salary preview), never for a plain table read.
        /// </summary>
        public static PagedResultVm<T> FromAll(List<T> items, int page, int pageSize)
        {
            var size = pageSize > 0 ? pageSize : 10;
            var currentPage = page < 1 ? 1 : page;

            return new PagedResultVm<T>
            {
                Items = items.Skip((currentPage - 1) * size).Take(size).ToList(),
                Page = currentPage,
                PageSize = size,
                TotalCount = items.Count
            };
        }
    }
}
