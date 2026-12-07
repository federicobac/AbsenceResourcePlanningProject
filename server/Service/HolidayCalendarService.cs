using System.ComponentModel.DataAnnotations;
using Infra;
using Service.Utils;

namespace Service;

public class HolidayCalendarService(
    MyDatabaseConnection db,
    HolidayDateService holidayDateService)
{
    public async Task<SharedHolidayCalendarDto> GetCalendarAsync(
        DateOnly startDate,
        DateOnly endDate)
    {
        // 1. Validate dates
        if (startDate == default || endDate == default)
            throw new ValidationException(
                "Start and end dates are required");

        if (endDate < startDate)
            throw new ValidationException(
                "End date cannot be before start date");

        DanishDate.ValidateHolidayDate(endDate);

        await holidayDateService.EnsurePublicHolidaysAsync(
            startDate,
            endDate);

        // 2. Retrieve approved employee holidays
        var approvedHolidays =
            (from holiday in db.HolidayRequests
                join employee in db.Users
                    on holiday.UserId equals employee.UserId
                where holiday.Status == HolidayRequest.Approved
                      && holiday.StartDate <= endDate
                      && holiday.EndDate >= startDate
                orderby holiday.StartDate, employee.Username
                select new
                {
                    employee.UserId,
                    employee.Username,
                    holiday.StartDate,
                    holiday.EndDate
                })
            .ToList()
            .Select(h => new EmployeeHolidayCalendarEntryDto(
                h.UserId,
                h.Username,
                h.StartDate,
                h.EndDate))
            .ToList();

        // 3. Retrieve public and company holidays
        var nonWorkingDays = db.HolidayDates
            .Where(h =>
                h.Date >= startDate &&
                h.Date <= endDate)
            .OrderBy(h => h.Date)
            .ToList()
            .Select(h => new HolidayDateDto(h))
            .ToList();

        // 4. Return the complete calendar
        return new SharedHolidayCalendarDto(
            startDate,
            endDate,
            approvedHolidays,
            nonWorkingDays);
    }
}