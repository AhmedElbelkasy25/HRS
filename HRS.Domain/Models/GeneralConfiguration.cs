namespace HRS.Domain.Models
{
    public class GeneralConfiguration
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;

        public double ExtraHourMultiplier { get; set; } = 1;

        public double DeductionHourMultiplier { get; set; } = 1;
    }
}
