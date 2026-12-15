namespace HRS.Domain.Models
{
    public class DailyReport
    {
        public int Id { get; set; }
        public DateTime Date { get; set; }
        public TimeSpan ArrivalTime { get; set; }
        public TimeSpan DepartureTime { get; set; }
        public string EmployeeId { get; set; } = string.Empty;
        public Employee Employee { get; set; } = null!;
    }
}
