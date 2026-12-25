namespace HRS.Application.ViewModels
{
    public class SalaryReportVm
    {
        public string? EmployeeId { get; set; }
        public int Month { get; set; }
        public int Year { get; set; }
        public List<StringOptionVm> Employees { get; set; } = [];
        public List<SalaryRowVm> Rows { get; set; } = [];
        public int TotalCount { get; set; }
        public double TotalNetSalary { get; set; }
    }

    public class SalaryRowVm
    {
        public int Id { get; set; }
        public string EmployeeId { get; set; } = string.Empty;
        public string EmployeeName { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;
        public double BasicSalary { get; set; }
        public int AttendanceDays { get; set; }
        public int AbsenceDays { get; set; }
        public double ExtraHours { get; set; }
        public double DeductedHours { get; set; }
        public double BonusMoney { get; set; }
        public double AbsenceDeduction { get; set; }
        public double DeductedMoney { get; set; }
        public double NetSalary { get; set; }
    }

    public class SalarySlipVm
    {
        public int Id { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;
        public int Month { get; set; }
        public int Year { get; set; }
        public double BasicSalary { get; set; }
        public int AttendanceDays { get; set; }
        public int AbsenceDays { get; set; }
        public double ExtraHours { get; set; }
        public double DeductedHours { get; set; }
        public double BonusMoney { get; set; }
        public double AbsenceDeduction { get; set; }
        public double DeductedMoney { get; set; }
        public double NetSalary { get; set; }
        public DateTime HiringDate { get; set; }
    }
}
