namespace HRS.Domain.Constants
{
    public static class Pages
    {
        public const string Employees = "Employees";
        public const string Users = "Users";
        public const string Groups = "Groups";
        public const string Settings = "Settings";
        public const string Departments = "Departments";
        public const string OfficialVacations = "OfficialVacations";
        public const string Attendance = "Attendance";
        public const string Salaries = "Salaries";

        public static string DisplayName(string page)
        {
            return page switch
            {
                Employees => "الموظفون",
                Users => "المستخدمون",
                Groups => "مجموعات المستخدمين",
                Settings => "الإعدادات العامة",
                Departments => "الأقسام",
                OfficialVacations => "الإجازات الرسمية",
                Attendance => "الحضور والانصراف",
                Salaries => "الرواتب",
                _ => page
            };
        }

        public static readonly string[] All =
        [
            Employees, Users, Groups, Settings, Departments, OfficialVacations, Attendance, Salaries
        ];
    }
}
