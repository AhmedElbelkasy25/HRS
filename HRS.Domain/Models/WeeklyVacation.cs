using HRS.Domain.Enums;

namespace HRS.Domain.Models
{
    public class WeeklyVacation
    {
        public int Id { get; set; }
        public WeekDays Day { get; set; }
    }
}
