using System.ComponentModel.DataAnnotations;

namespace Service.Utils;

public static class DanishDate
{
    private static readonly TimeZoneInfo DenmarkTimeZone =
        TimeZoneInfo.FindSystemTimeZoneById("Europe/Copenhagen");

    public static DateOnly Today()
    {
        var danishTime = TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.UtcNow, DenmarkTimeZone);

        return DateOnly.FromDateTime(danishTime);
    }

    public static DateOnly MaxHolidayDate => Today().AddYears(3);

    public static void ValidateHolidayDate(DateOnly date)
    {
        if (date > MaxHolidayDate)
            throw new ValidationException(
                $"Date cannot be later than {MaxHolidayDate:yyyy-MM-dd}");
    }
}