using HRS.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace HRS.Application.ViewModels
{
    public class EmployeeListVm
    {
        public string Id { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;
        public string Nationality { get; set; } = string.Empty;
        public DateTime HiringDate { get; set; }
        public double Salary { get; set; }
    }

    public class EmployeeFormVm
    {
        public string? Id { get; set; }

        [Required(ErrorMessage = "This field is required")]
        [Display(Name = "Full name")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "This field is required")]
        [Display(Name = "Username")]
        public string UserName { get; set; } = string.Empty;

        [Required(ErrorMessage = "This field is required")]
        [EmailAddress(ErrorMessage = "Please enter a valid email")]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string? Password { get; set; }

        [Display(Name = "Address")]
        public string? Address { get; set; }

        [Required(ErrorMessage = "Please enter a valid phone number")]
        [RegularExpression(@"^\d{11}$", ErrorMessage = "Please enter a valid phone number")]
        [Display(Name = "Phone number")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter a valid birth date")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        [Display(Name = "Birth date")]
        public DateTime? BirthDate { get; set; }

        [Required(ErrorMessage = "This field is required")]
        [Display(Name = "Gender")]
        public EmployeeGender? Gender { get; set; }

        [Required(ErrorMessage = "This field is required")]
        [Display(Name = "Nationality")]
        public string Nationality { get; set; } = string.Empty;

        [Required(ErrorMessage = "The national id must be at least 14 digits")]
        [RegularExpression(@"^\d{14,}$", ErrorMessage = "The national id must be at least 14 digits")]
        [Display(Name = "National id")]
        public string NationId { get; set; } = string.Empty;

        [Required(ErrorMessage = "This field is required")]
        [Display(Name = "Department")]
        public int? DepartmentId { get; set; }

        [Required(ErrorMessage = "Please enter a valid hiring date")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        [Display(Name = "Hiring date")]
        public DateTime? HiringDate { get; set; }

        [Required(ErrorMessage = "Please enter a valid salary")]
        [Range(1, double.MaxValue, ErrorMessage = "Please enter a valid salary")]
        [Display(Name = "Salary")]
        public double? Salary { get; set; }

        [Required(ErrorMessage = "This field is required")]
        [DataType(DataType.Time)]
        [DisplayFormat(DataFormatString = @"{0:hh\:mm}", ApplyFormatInEditMode = true)]
        [Display(Name = "Arrival time")]
        public TimeSpan? ArrivalTime { get; set; }

        [Required(ErrorMessage = "This field is required")]
        [DataType(DataType.Time)]
        [DisplayFormat(DataFormatString = @"{0:hh\:mm}", ApplyFormatInEditMode = true)]
        [Display(Name = "Departure time")]
        public TimeSpan? DepartureTime { get; set; }

        public List<OptionVm> Departments { get; set; } = [];

        public bool IsEdit => !string.IsNullOrEmpty(Id);
    }
}
