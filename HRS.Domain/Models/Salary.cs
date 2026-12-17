namespace HRS.Domain.Models
{
    public class Salary
    {
        public int Id { get; set; }
        public int Month { get; set; }
        public int Year { get; set; }
        public double NetSalary { get; set; }
        public int AttendanceDays { get; set; }
        public int AbsenceDays { get; set; }
        public double ExtraHours { get; set; }
        public double BonusMoney { get; set; }
        public double DeductedMoney { get; set; }
        public double DeductedHours { get; set; }
        public string EmployeeId { get; set; } = string.Empty;
        public Employee Employee { get; set; } = null!;
    }
}
