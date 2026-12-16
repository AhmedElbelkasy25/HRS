namespace HRS.Models
{
    public class DashboardCardVm
    {
        public string Label { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
        public string Hint { get; set; } = string.Empty;
        public string Icon { get; set; } = "ti-chart-bar";
        public string Controller { get; set; } = "Home";
    }

    public class DashboardVm
    {
        public List<DashboardCardVm> Cards { get; set; } = [];
    }
}
