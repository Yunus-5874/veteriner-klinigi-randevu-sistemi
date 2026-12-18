using System;

namespace VetClinicSystem.Services
{
    public static class ClinicClock
    {
        public static TimeZoneInfo Zone { get; }
            = FindZone();

        public static DateTime Now =>
            TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Zone);

        public static DateTime Today =>
            TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.UtcNow,
                Zone).Date;

        public static DateTime FromUtc(DateTime utc) =>
            TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.SpecifyKind(
                    utc,
                    DateTimeKind.Utc),
                Zone);

        private static TimeZoneInfo FindZone()
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(
                    "Europe/Istanbul");
            }
            catch (TimeZoneNotFoundException)
            {
                return TimeZoneInfo.FindSystemTimeZoneById(
                    "Turkey Standard Time");
            }
        }
    }
}