using System;
using System.Collections.Generic;
using System.Text;

namespace HRS.Application.Adjustments
{
    public interface IBusinessClock
    {
        TimeZoneInfo TimeZone { get; }

        DateTime Today { get; }
    }

    public sealed class BusinessClock : IBusinessClock
    {
        public const string DefaultTimeZoneId = "Africa/Cairo";

        public BusinessClock(string? timeZoneId)
        {
            TimeZone = Resolve(timeZoneId);
        }

        public TimeZoneInfo TimeZone { get; }

        public DateTime Today => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZone).Date;

        private static TimeZoneInfo Resolve(string? timeZoneId)
        {
            
            string?[] candidates = [timeZoneId, DefaultTimeZoneId, "Egypt Standard Time"];

            foreach (var candidate in candidates)
            {
                if (string.IsNullOrWhiteSpace(candidate))
                {
                    continue;
                }

                try
                {
                    return TimeZoneInfo.FindSystemTimeZoneById(candidate);
                }
                catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
                {
                }
            }

            return TimeZoneInfo.Local;
        }
    }
}
