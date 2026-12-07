using System.ComponentModel.DataAnnotations;
using Infra;
using LinqToDB;
using Microsoft.Extensions.Logging;
using Service.Security;
using Service.Utils;

namespace Service;

public class AutomaticHolidayAccrualService(
    MyDatabaseConnection db,
    HolidayAccrualService accrualService,
    ILogger<AutomaticHolidayAccrualService> logger)
{
    // Serializes startup and on-demand posting within this API process.
    private static readonly object PostingLock = new();

    public void EnsureAllEmployees()
    {
        lock (PostingLock)
        {
            var employeeIds = db.Users
                .Where(u => u.Role == UserRoles.Employee)
                .Select(u => u.UserId)
                .ToList();

            foreach (var userId in employeeIds)
                EnsureEmployeeCore(userId);
        }
    }

    public void EnsureEmployee(string userId)
    {
        lock (PostingLock)
        {
            if (!db.Users.Any(u => u.UserId == userId && u.Role == UserRoles.Employee))
                return;

            EnsureEmployeeCore(userId);
        }
    }

    private void EnsureEmployeeCore(string userId)
    {
        var firstSchedule = db.WorkingSchedules
            .Where(s => s.UserId == userId)
            .OrderBy(s => s.ValidFrom)
            .FirstOrDefault();

        if (firstSchedule is null)
        {
            logger.LogWarning("Employee {UserId} has no working schedule; accrual posting skipped", userId);
            return;
        }

        var firstMonth = new DateOnly(firstSchedule.ValidFrom.Year, firstSchedule.ValidFrom.Month, 1);
        var today = DanishDate.Today();
        var currentMonth = new DateOnly(today.Year, today.Month, 1);

        for (var month = firstMonth; month < currentMonth; month = month.AddMonths(1))
        {
            if (db.AccrualPostingMonths.Any(m => m.UserId == userId && m.MonthStart == month))
                continue;

            try
            {
                // Reuses existing rules, schedule, absence, ledger and duplicate checks.
                accrualService.PostCompletedMonth(userId, month);

                // A failed month is never marked complete; a later request can retry.
                db.Insert(new AccrualPostingMonth
                {
                    UserId = userId,
                    MonthStart = month,
                    CompletedAtUtc = DateTime.UtcNow
                });
            }
            catch (ValidationException ex)
            {
                // Missing schedule periods and invalid historical data remain unresolved;
                // we do not invent accrual rules to cover them.
                logger.LogWarning(ex,
                    "Automatic accrual posting skipped for employee {UserId}, month {Month}",
                    userId, month);
            }
        }
    }
}
