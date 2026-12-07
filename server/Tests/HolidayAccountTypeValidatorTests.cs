using System.ComponentModel.DataAnnotations;
using Infra;
using Service.Utils;

namespace Tests;

public class HolidayAccountTypeValidatorTests
{
    [Theory]
    [InlineData(HolidayAccount.Statutory)]
    [InlineData(HolidayAccount.SixthWeek)]
    public void EnsureValid_KnownAccountType_DoesNotThrow(string accountType)
    {
        HolidayAccountTypeValidator.EnsureValid(accountType);
    }

    [Theory]
    [InlineData("")]
    [InlineData("UNKNOWN")]
    [InlineData("statutory")]
    public void EnsureValid_InvalidAccountType_ThrowsValidationException(string accountType)
    {
        var exception = Assert.Throws<ValidationException>(() =>
            HolidayAccountTypeValidator.EnsureValid(accountType));

        Assert.Equal("Invalid holiday account type", exception.Message);
    }
}