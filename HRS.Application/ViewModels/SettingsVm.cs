using System.ComponentModel.DataAnnotations;

namespace HRS.Application.ViewModels
{
    public class SettingsVm
    {
        [Required(ErrorMessage = "من فضلك ادخل قيمة ساعة الإضافي")]
        [Range(1, 10, ErrorMessage = "من فضلك ادخل قيمة ساعة الإضافي")]
        [Display(Name = "ساعة الإضافي تساوي (ساعات)")]
        public double ExtraHourMultiplier { get; set; } = 1;

        [Required(ErrorMessage = "من فضلك ادخل قيمة ساعة الخصم")]
        [Range(1, 10, ErrorMessage = "من فضلك ادخل قيمة ساعة الخصم")]
        [Display(Name = "ساعة التأخير تُخصم بـ (ساعات)")]
        public double DeductionHourMultiplier { get; set; } = 1;

        [Display(Name = "الإجازات الأسبوعية")]
        public List<int> SelectedDays { get; set; } = [];
    }
}
