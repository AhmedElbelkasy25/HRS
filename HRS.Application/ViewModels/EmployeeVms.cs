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

        [Display(Name = "الاسم بالكامل")]
        public string FullName { get; set; } = string.Empty;

        [Display(Name = "اسم المستخدم")]
        public string UserName { get; set; } = string.Empty;

        [Display(Name = "البريد الإلكتروني")]
        public string Email { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Display(Name = "كلمة المرور")]
        public string? Password { get; set; }

        [Display(Name = "العنوان")]
        public string? Address { get; set; }

        [Display(Name = "رقم التليفون")]
        public string PhoneNumber { get; set; } = string.Empty;

        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        [Display(Name = "تاريخ الميلاد")]
        public DateTime? BirthDate { get; set; }

        [Display(Name = "النوع")]
        public EmployeeGender? Gender { get; set; }

        [Display(Name = "الجنسية")]
        public string Nationality { get; set; } = string.Empty;

        [Display(Name = "الرقم القومي")]
        public string NationId { get; set; } = string.Empty;

        [Display(Name = "القسم")]
        public int? DepartmentId { get; set; }

        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        [Display(Name = "تاريخ التعاقد")]
        public DateTime? HiringDate { get; set; }

        [Display(Name = "الراتب")]
        public double? Salary { get; set; }

        [DataType(DataType.Time)]
        [DisplayFormat(DataFormatString = @"{0:HH\:mm}", ApplyFormatInEditMode = true)]
        [Display(Name = "موعد الحضور")]
        public TimeSpan? ArrivalTime { get; set; }

        [DataType(DataType.Time)]
        [DisplayFormat(DataFormatString = @"{0:HH\:mm}", ApplyFormatInEditMode = true)]
        [Display(Name = "موعد الانصراف")]
        public TimeSpan? DepartureTime { get; set; }

        public List<OptionVm> Departments { get; set; } = [];

        public bool IsEdit => !string.IsNullOrEmpty(Id);
    }
}
