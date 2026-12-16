using System.ComponentModel.DataAnnotations;

namespace HRS.Application.ViewModels
{
    public class OfficialVacationVm
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "This field is required")]
        [Display(Name = "Name")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "This field is required")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        [Display(Name = "Date")]
        public DateTime? Date { get; set; }
    }

    public class OfficialVacationListVm
    {
        public int Year { get; set; }
        public List<OfficialVacationVm> Vacations { get; set; } = [];
        public List<int> Years { get; set; } = [];
        public OfficialVacationVm? Editing { get; set; }
    }
}
