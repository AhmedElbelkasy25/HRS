using HRS.Domain.Constants;

namespace HRS.Models
{
    public record NavItem(string Page, string Controller, string Label, string Icon);

    public static class NavMenu
    {
        public static readonly NavItem[] HumanResources =
        [
            new(Pages.Employees, "Employees", "الموظفون", "ti-users"),
            new(Pages.Departments, "Departments", "الأقسام", "ti-building"),
            new(Pages.Attendance, "Attendance", "الحضور والانصراف", "ti-clock"),
            new(Pages.Salaries, "Salaries", "الرواتب", "ti-wallet"),
            new(Pages.OfficialVacations, "OfficialVacations", "الإجازات الرسمية", "ti-calendar-event"),
        ];

        public static readonly NavItem[] Administration =
        [
            new(Pages.Users, "Users", "المستخدمون", "ti-user-shield"),
            new(Pages.Groups, "Groups", "مجموعات المستخدمين", "ti-users-group"),
            new(Pages.Settings, "Settings", "الإعدادات العامة", "ti-settings"),
        ];

        public static IEnumerable<NavItem> All => HumanResources.Concat(Administration);
    }
}
