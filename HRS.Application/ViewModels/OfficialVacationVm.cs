using System.ComponentModel.DataAnnotations;

namespace HRS.Application.ViewModels
{
    public class OfficialVacationVm
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "هذا الحقل مطلوب")]
        [Display(Name = "الاسم")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "هذا الحقل مطلوب")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        [Display(Name = "التاريخ")]
        public DateTime? Date { get; set; }
    }

    public class OfficialVacationListVm
    {
        public int Year { get; set; }
        public List<OfficialVacationVm> Vacations { get; set; } = [];
        public List<int> Years { get; set; } = [];
        public int TotalCount { get; set; }
        public OfficialVacationVm? Editing { get; set; }
    }
}
