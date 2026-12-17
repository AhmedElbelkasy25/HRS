namespace HRS.Domain.Models
{
    public class GeneralConfiguration
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;

        // How many working hours an extra hour is worth, for example 2 means one extra hour is paid twice.
        public double ExtraHourMultiplier { get; set; } = 1;

        // How many working hours one hour of lateness or early leave is worth when deducting.
        public double DeductionHourMultiplier { get; set; } = 1;
    }
}
