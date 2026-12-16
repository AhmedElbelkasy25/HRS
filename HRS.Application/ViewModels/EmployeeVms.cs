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
        [Display(Name = "الاسم بالكامل")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "هذا الحقل مطلوب")]
        [Display(Name = "اسم المستخدم")]
        public string UserName { get; set; } = string.Empty;

        [Required(ErrorMessage = "هذا الحقل مطلوب")]
        [EmailAddress(ErrorMessage = "من فضلك ادخل بريد إلكتروني صحيح")]
        [Display(Name = "البريد الإلكتروني")]
        public string Email { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Display(Name = "كلمة المرور")]
        public string? Password { get; set; }

        [Display(Name = "العنوان")]
        public string? Address { get; set; }

        [Required(ErrorMessage = "من فضلك ادخل رقم تليفون صحيح")]
        [RegularExpression(@"^\d{11}$", ErrorMessage = "من فضلك ادخل رقم تليفون صحيح")]
        [Display(Name = "رقم التليفون")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "من فضلك ادخل تاريخ الميلاد الصحيح")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        [Display(Name = "تاريخ الميلاد")]
        public DateTime? BirthDate { get; set; }

        [Required(ErrorMessage = "هذا الحقل مطلوب")]
        [Display(Name = "النوع")]
        public EmployeeGender? Gender { get; set; }

        [Required(ErrorMessage = "هذا الحقل مطلوب")]
        [Display(Name = "الجنسية")]
        public string Nationality { get; set; } = string.Empty;

        [Required(ErrorMessage = "يجب الا يقل الرقم القومى عن 14 رقم !")]
        [RegularExpression(@"^\d{14,}$", ErrorMessage = "يجب الا يقل الرقم القومى عن 14 رقم !")]
        [Display(Name = "الرقم القومي")]
        public string NationId { get; set; } = string.Empty;

        [Required(ErrorMessage = "هذا الحقل مطلوب")]
        [Display(Name = "القسم")]
        public int? DepartmentId { get; set; }

        [Required(ErrorMessage = "من فضلك ادخل تاريخ تعاقد صحيح")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        [Display(Name = "تاريخ التعاقد")]
        public DateTime? HiringDate { get; set; }

        [Required(ErrorMessage = "من فضلك ادخل راتب صحيح")]
        [Range(1, double.MaxValue, ErrorMessage = "من فضلك ادخل راتب صحيح")]
        [Display(Name = "الراتب")]
        public double? Salary { get; set; }

        [Required(ErrorMessage = "هذا الحقل مطلوب")]
        [DataType(DataType.Time)]
        [DisplayFormat(DataFormatString = @"{0:hh\:mm}", ApplyFormatInEditMode = true)]
        [Display(Name = "موعد الحضور")]
        public TimeSpan? ArrivalTime { get; set; }

        [Required(ErrorMessage = "هذا الحقل مطلوب")]
        [DataType(DataType.Time)]
        [DisplayFormat(DataFormatString = @"{0:hh\:mm}", ApplyFormatInEditMode = true)]
        [Display(Name = "موعد الانصراف")]
        public TimeSpan? DepartureTime { get; set; }

        public List<OptionVm> Departments { get; set; } = [];

        public bool IsEdit => !string.IsNullOrEmpty(Id);
    }
}
