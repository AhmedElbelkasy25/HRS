namespace HRS.Domain.Models
{
    public class OfficialVacation
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public DateTime Date { get; set; }
    }
}
