using System.Globalization;

namespace BlindSystem.Service.AuthenSystem
{
    public static class JwtTokenLifetime
    {
        public static double GetDurationInDays(string? configuredDuration)
        {
            var value = configuredDuration ?? "30";
            if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var days)
                || !double.IsFinite(days)
                || days <= 0)
            {
                throw new InvalidOperationException("JWT:DurationInDays must be a finite positive number.");
            }

            return days;
        }

        public static DateTime GetExpirationDate(string? configuredDuration, DateTime? now = null)
        {
            try
            {
                return (now ?? DateTime.UtcNow).AddDays(GetDurationInDays(configuredDuration));
            }
            catch (ArgumentOutOfRangeException exception)
            {
                throw new InvalidOperationException("JWT:DurationInDays exceeds the supported date range.", exception);
            }
        }
    }
}
