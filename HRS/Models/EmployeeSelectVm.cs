namespace HRS.Models
{
    public class EmployeeSelectVm
    {
        public string Name { get; set; } = "EmployeeId";
        public string? SelectedId { get; set; }
        public string? SelectedText { get; set; }
        public string? Url { get; set; }
        public string Placeholder { get; set; } = "ابحث باسم الموظف...";
    }
}
