using System.ComponentModel.DataAnnotations;

namespace Service.Utils;

public static class DanishDate
{
    // Returns the current calendar date (DateOnly) in the Danish time zone
    private static readonly TimeZoneInfo DenmarkTimeZone =
        TimeZoneInfo.FindSystemTimeZoneById("Europe/Copenhagen");

    public static DateOnly Today()
    {
        var danishTime = TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.UtcNow, DenmarkTimeZone);

        return DateOnly.FromDateTime(danishTime);
    }

    // Calculate 3 years range
    public static DateOnly MaxHolidayDate => Today().AddYears(3);

    public static void ValidateHolidayDate(DateOnly date)
    {
        if (date > MaxHolidayDate)
            throw new ValidationException($"Date cannot be later than {MaxHolidayDate:yyyy-MM-dd}");
    }
}