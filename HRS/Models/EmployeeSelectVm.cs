namespace HRS.Models
{
    /// <summary>
    /// Settings for the searchable employee picker.
    /// </summary>
    public class EmployeeSelectVm
    {
        public string Name { get; set; } = "EmployeeId";
        public string? SelectedId { get; set; }
        public string? SelectedText { get; set; }
        public string? Url { get; set; }
        public string Placeholder { get; set; } = "ابحث باسم الموظف...";
    }
}
