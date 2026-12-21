using HRS.Domain.Enums;

namespace HRS.Domain.Models
{
    public class Employee : ApplicationUser
    {
        public const int EmployeeNameKeyMaxLength = 300;
        public const string EmployeeNameKeyIndexName = "IX_AspNetUsers_EmployeeNameKey";
        public string? EmployeeNameKey { get; set; }
        public EmployeeGender Gender { get; set; }
        public string Nationality { get; set; } = string.Empty;
        public string NationId { get; set; } = string.Empty;
        public DateTime BirthDate { get; set; }
        public int DepartmentId { get; set; }
        public Department Department { get; set; } = null!;
        public WorkInfo WorkInfo { get; set; } = null!;
        public ICollection<Salary> Salaries { get; set; } = [];
        public ICollection<DailyReport> DailyReports { get; set; } = [];
    }
}
