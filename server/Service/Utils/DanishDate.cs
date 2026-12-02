namespace Service.Utils;

public static class DanishDate
{
    private static readonly TimeZoneInfo DenmarkTimeZone =
        TimeZoneInfo.FindSystemTimeZoneById("Europe/Copenhagen");

    public static DateOnly Today()
    {
        var danishTime = TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.UtcNow,
            DenmarkTimeZone);

        return DateOnly.FromDateTime(danishTime);
    }
}

// Returns the current calendar date (DateOnly) in the Danish time zone (refactored)