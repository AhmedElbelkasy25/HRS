using HRS.Domain.Enums;

namespace HRS.Models
{
    /// <summary>
    /// Arabic text for the values that come from enums and for the month names,
    /// so the screens do not depend on the server culture.
    /// </summary>
    public static class DisplayNames
    {
        private static readonly string[] ArabicMonths =
        [
            "يناير", "فبراير", "مارس", "أبريل", "مايو", "يونيو",
            "يوليو", "أغسطس", "سبتمبر", "أكتوبر", "نوفمبر", "ديسمبر"
        ];

        public static string Gender(EmployeeGender? gender)
        {
            return gender switch
            {
                EmployeeGender.Male => "ذكر",
                EmployeeGender.Female => "أنثى",
                _ => "-"
            };
        }

        public static string Day(WeekDays day)
        {
            return day switch
            {
                WeekDays.Saturday => "السبت",
                WeekDays.Sunday => "الأحد",
                WeekDays.Monday => "الاثنين",
                WeekDays.Tuesday => "الثلاثاء",
                WeekDays.Wednesday => "الأربعاء",
                WeekDays.Thursday => "الخميس",
                WeekDays.Friday => "الجمعة",
                _ => day.ToString()
            };
        }

        public static string UserType(string? userType)
        {
            return userType switch
            {
                "Hr" => "موارد بشرية",
                "Employee" => "موظف",
                "User" => "مستخدم",
                _ => userType ?? string.Empty
            };
        }

        public static string Month(int month)
        {
            return month is >= 1 and <= 12 ? ArabicMonths[month - 1] : month.ToString();
        }

        public static string Time(TimeSpan? value)
        {
            return value?.ToString(@"hh\:mm") ?? "-";
        }

        public static string Date(DateTime? value)
        {
            return value?.ToString("yyyy-MM-dd") ?? "-";
        }

        public static string Money(double value)
        {
            return value.ToString("N2");
        }
    }
}
