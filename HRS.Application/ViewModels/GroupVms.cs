using System.ComponentModel.DataAnnotations;

namespace HRS.Application.ViewModels
{
    public class GroupListVm
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int UsersCount { get; set; }
        public int PagesCount { get; set; }
    }

    public class PagePermissionVm
    {
        public int PageId { get; set; }
        public string PageName { get; set; } = string.Empty;
        public bool CanView { get; set; }
        public bool CanAdd { get; set; }
        public bool CanEdit { get; set; }
        public bool CanDelete { get; set; }
    }

    public class GroupFormVm
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Please enter the group name")]
        [Display(Name = "Group name")]
        public string Name { get; set; } = string.Empty;

        public List<PagePermissionVm> Permissions { get; set; } = [];

        public bool IsEdit => Id > 0;
    }
}
