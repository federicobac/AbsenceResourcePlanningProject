using System.ComponentModel.DataAnnotations;

namespace Service.Utils;

public static class HolidayDateLimit
{
    public static DateOnly MaxDate => DanishDate.Today().AddYears(3);

    public static void Validate(DateOnly date)
    {
        if (date > MaxDate)
            throw new ValidationException(
                $"Date cannot be later than {MaxDate:yyyy-MM-dd}");
    }
}