namespace HRS.Models
{
    /// <summary>
    /// Small view model for the pagination bar shared by the list screens.
    /// The list screens slice the collection returned by the services.
    /// </summary>
    public class PagerVm
    {
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public int TotalCount { get; set; }
        public int TotalPages { get; set; } = 1;
        public string Action { get; set; } = "Index";
        public string? Controller { get; set; }
        public string ItemLabel { get; set; } = "سجل";
        public Dictionary<string, string?> Route { get; set; } = new();

        public static PagerVm Create(int page, int pageSize, int totalCount, string action, string? controller = null, string itemLabel = "سجل")
        {
            var totalPages = pageSize <= 0 ? 1 : (int)Math.Ceiling(totalCount / (double)pageSize);

            if (totalPages < 1)
            {
                totalPages = 1;
            }

            return new PagerVm
            {
                Page = page < 1 ? 1 : page,
                PageSize = pageSize,
                TotalCount = totalCount,
                TotalPages = totalPages,
                Action = action,
                Controller = controller,
                ItemLabel = itemLabel
            };
        }

        public IEnumerable<int> Window(int radius = 2)
        {
            var start = Math.Max(1, Page - radius);
            var end = Math.Min(TotalPages, Page + radius);

            for (var page = start; page <= end; page++)
            {
                yield return page;
            }
        }

        public Dictionary<string, string?> RouteFor(int page)
        {
            var route = new Dictionary<string, string?>(Route)
            {
                ["page"] = page.ToString()
            };

            return route;
        }
    }
}
