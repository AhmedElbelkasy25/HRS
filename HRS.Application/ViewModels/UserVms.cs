using System.ComponentModel.DataAnnotations;

namespace HRS.Application.ViewModels
{
    public class UserListVm
    {
        public string Id { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string GroupName { get; set; } = string.Empty;
        public string UserType { get; set; } = string.Empty;
    }

    public class UserFormVm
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

        [Display(Name = "Phone number")]
        public string? PhoneNumber { get; set; }

        [Display(Name = "Address")]
        public string? Address { get; set; }

        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string? Password { get; set; }

        [Display(Name = "Group")]
        public int? GroupRuleId { get; set; }

        public List<OptionVm> Groups { get; set; } = [];

        public bool IsEdit => !string.IsNullOrEmpty(Id);
    }
}
