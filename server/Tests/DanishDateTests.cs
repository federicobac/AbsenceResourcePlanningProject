using System.ComponentModel.DataAnnotations;
using Service.Utils;

namespace Tests;

public class DanishDateTests
{
    [Fact]
    public void ValidateHolidayDate_Today_IsAllowed()
    {
        DanishDate.ValidateHolidayDate(DanishDate.Today());
    }

    [Fact]
    public void ValidateHolidayDate_MaximumDate_IsAllowed()
    {
        DanishDate.ValidateHolidayDate(DanishDate.MaxHolidayDate);
    }

    [Fact]
    public void ValidateHolidayDate_AfterMaximum_ThrowsValidationException()
    {
        var date = DanishDate.MaxHolidayDate.AddDays(1);

        Assert.Throws<ValidationException>(() =>
            DanishDate.ValidateHolidayDate(date));
    }
}