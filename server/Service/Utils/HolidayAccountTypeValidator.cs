using System.ComponentModel.DataAnnotations;
using Infra;

namespace Service.Utils;

public static class HolidayAccountTypeValidator
{
    public static void EnsureValid(string accountType)
    {
        if (accountType is not (HolidayAccount.Statutory or HolidayAccount.SixthWeek))
        {
            throw new ValidationException("Invalid holiday account type");
        }
    }
}