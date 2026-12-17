namespace HRS.Models
{
    /// <summary>
    /// The values the 12 hour clock fields need: the name of the time input they
    /// belong to and the current time, so the fields start on the stored value.
    /// </summary>
    public class TimeFieldVm
    {
        public string Name { get; set; } = string.Empty;

        public TimeSpan? Value { get; set; }
    }
}
