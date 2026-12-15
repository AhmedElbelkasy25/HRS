namespace HRS.Domain.Models
{
    public class WorkInfo
    {
        public int Id { get; set; }
        public DateTime HiringDate { get; set; }
        public TimeSpan ArrivalTime { get; set; }
        public TimeSpan DepartureTime { get; set; }
        public double Salary { get; set; }
        public string EmployeeId { get; set; } = string.Empty;
        public Employee Employee { get; set; } = null!;
    }
}
