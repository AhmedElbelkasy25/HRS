using System.ComponentModel.DataAnnotations;

namespace HRS.Application.ViewModels
{
    public class AttendanceSearchVm
    {
        [Display(Name = "Employee name")]
        public string? EmployeeName { get; set; }

        [Display(Name = "Department")]
        public int? DepartmentId { get; set; }

        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        [Display(Name = "From")]
        public DateTime? From { get; set; }

        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        [Display(Name = "To")]
        public DateTime? To { get; set; }

        public int Page { get; set; } = 1;
        public int TotalPages { get; set; }
        public int TotalCount { get; set; }

        public bool HasFilters => !string.IsNullOrWhiteSpace(EmployeeName) || DepartmentId is not null || From is not null || To is not null;

        public List<OptionVm> Departments { get; set; } = [];
        public List<AttendanceRowVm> Rows { get; set; } = [];
    }

    public class AttendanceRowVm
    {
        public int Id { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public string DepartmentName { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public TimeSpan ArrivalTime { get; set; }
        public TimeSpan DepartureTime { get; set; }
    }

    public class DailyReportFormVm
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "هذا الحقل مطلوب")]
        [Display(Name = "Employee")]
        public string? EmployeeId { get; set; }

        [Required(ErrorMessage = "هذا الحقل مطلوب")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        [Display(Name = "Date")]
        public DateTime? Date { get; set; }

        [Required(ErrorMessage = "هذا الحقل مطلوب")]
        [DataType(DataType.Time)]
        [DisplayFormat(DataFormatString = @"{0:hh\:mm}", ApplyFormatInEditMode = true)]
        [Display(Name = "Arrival time")]
        public TimeSpan? ArrivalTime { get; set; }

        [Required(ErrorMessage = "هذا الحقل مطلوب")]
        [DataType(DataType.Time)]
        [DisplayFormat(DataFormatString = @"{0:hh\:mm}", ApplyFormatInEditMode = true)]
        [Display(Name = "Departure time")]
        public TimeSpan? DepartureTime { get; set; }

        public List<StringOptionVm> Employees { get; set; } = [];

        public bool IsEdit => Id > 0;
    }
}
