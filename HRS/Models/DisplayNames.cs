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

        /// <summary>
        /// A clock time on the 12 hour clock with the Arabic morning/evening marker,
        /// so 17:00 reads "5:00 م" and midnight reads "12:00 ص".
        /// </summary>
        public static string Time(TimeSpan? value)
        {
            if (value is null)
            {
                return "-";
            }

            var time = value.Value;
            var hours = ((time.Hours % 24) + 24) % 24;
            var hour = hours % 12 == 0 ? 12 : hours % 12;
            var marker = hours < 12 ? "ص" : "م";

            return $"{hour}:{time.Minutes:00} {marker}";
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
