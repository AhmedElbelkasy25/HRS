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

        [Required(ErrorMessage = "هذا الحقل مطلوب")]
        [Display(Name = "Full name")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "هذا الحقل مطلوب")]
        [Display(Name = "Username")]
        public string UserName { get; set; } = string.Empty;

        [Required(ErrorMessage = "هذا الحقل مطلوب")]
        [EmailAddress(ErrorMessage = "Please enter a valid email")]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string? Password { get; set; }

        [Display(Name = "Address")]
        public string? Address { get; set; }

        [Required(ErrorMessage = "من فضلك ادخل رقم تليفون صحيح")]
        [RegularExpression(@"^\d{11}$", ErrorMessage = "من فضلك ادخل رقم تليفون صحيح")]
        [Display(Name = "Phone number")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "من فضلك ادخل تاريخ الميلاد الصحيح")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        [Display(Name = "Birth date")]
        public DateTime? BirthDate { get; set; }

        [Required(ErrorMessage = "هذا الحقل مطلوب")]
        [Display(Name = "Gender")]
        public EmployeeGender? Gender { get; set; }

        [Required(ErrorMessage = "هذا الحقل مطلوب")]
        [Display(Name = "Nationality")]
        public string Nationality { get; set; } = string.Empty;

        [Required(ErrorMessage = "يجب الا يقل الرقم القومى عن 14 رقم !")]
        [RegularExpression(@"^\d{14,}$", ErrorMessage = "يجب الا يقل الرقم القومى عن 14 رقم !")]
        [Display(Name = "National id")]
        public string NationId { get; set; } = string.Empty;

        [Required(ErrorMessage = "هذا الحقل مطلوب")]
        [Display(Name = "Department")]
        public int? DepartmentId { get; set; }

        [Required(ErrorMessage = "من فضلك ادخل تاريخ تعاقد صحيح")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        [Display(Name = "Hiring date")]
        public DateTime? HiringDate { get; set; }

        [Required(ErrorMessage = "من فضلك ادخل راتب صحيح")]
        [Range(1, double.MaxValue, ErrorMessage = "من فضلك ادخل راتب صحيح")]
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
