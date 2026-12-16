namespace HRS.Application.ViewModels
{
    public class PagedResultVm<T>
    {
        public List<T> Items { get; set; } = [];
        public int Page { get; set; } = 1;
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
        public int TotalPages => PageSize <= 0 ? 1 : (int)Math.Ceiling(TotalCount / (double)PageSize);
    }
}
