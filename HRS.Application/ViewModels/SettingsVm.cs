using System.ComponentModel.DataAnnotations;

namespace HRS.Application.ViewModels
{
    public class SettingsVm
    {
        [Required(ErrorMessage = "Please enter the extra hour value")]
        [Range(1, 10, ErrorMessage = "Please enter the extra hour value")]
        [Display(Name = "Extra hour is worth (hours)")]
        public double ExtraHourMultiplier { get; set; } = 1;

        [Required(ErrorMessage = "Please enter the deduction hour value")]
        [Range(1, 10, ErrorMessage = "Please enter the deduction hour value")]
        [Display(Name = "Late hour is deducted as (hours)")]
        public double DeductionHourMultiplier { get; set; } = 1;

        [Display(Name = "Weekly vacation days")]
        public List<int> SelectedDays { get; set; } = [];
    }
}
