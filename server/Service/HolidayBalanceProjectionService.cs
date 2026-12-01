using System.ComponentModel.DataAnnotations;
using Infra;

namespace Service;

public class HolidayBalanceProjectionService(
    MyDatabaseConnection db,
    HolidayAccountService holidayAccountService,
    HolidayAccrualService holidayAccrualService)
{ 
    private static DateOnly Today()
    {
        var timezone = TimeZoneInfo.FindSystemTimeZoneById(
            "Europe/Copenhagen");

        var danishTime = TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.UtcNow,
            timezone);

        return DateOnly.FromDateTime(danishTime);
    }
    
    
    public ProjectedHolidayBalanceDto GetProjectedBalance(
        string userId,
        string accountType,
        DateOnly date)
    {
        if (date == default)
            throw new ValidationException("Projection date is required");

        if (accountType is not (HolidayAccount.Statutory or HolidayAccount.SixthWeek))
            throw new ValidationException("Invalid holiday account type");

        var accounts = holidayAccountService
            .GetProjectionAccounts(userId, date)
            .Where(a => a.AccountType == accountType)
            .OrderBy(a => a.UsagePeriodEnd)
            .ToList();

        var results = new List<ProjectedHolidayAccountDto>();

        foreach (var account in accounts)
        {
            // Calculate total entitlement earned through this date.
            decimal earnedHours =
                holidayAccrualService.CalculateAccruedHours(
                    userId,
                    account,
                    date);

            // Include deductions, transfers and reversals,
            // but not posted accrual (already calculated above).
            decimal otherEntries = 0m;

            if (!string.IsNullOrEmpty(account.HolidayAccountId))
            {
                otherEntries = db.HolidayAccountEntries
                    .Where(e =>
                        e.HolidayAccountId == account.HolidayAccountId &&
                        e.EntryType != "ACCRUAL" &&
                        e.EntryType != "ACCRUAL_ADJUSTMENT" &&
                        e.EffectiveDate <= date)
                    .Select(e => e.Hours)
                    .ToList()
                    .Sum();
            }

            decimal balance = earnedHours + otherEntries;

            results.Add(new ProjectedHolidayAccountDto(
                account.AccountType,
                account.EarningPeriodStart,
                account.EarningPeriodEnd,
                account.UsagePeriodEnd,
                earnedHours,
                otherEntries,
                balance));
        }

        return new ProjectedHolidayBalanceDto(
            userId,
            accountType,
            date,
            results.Sum(a => a.BalanceHours),
            results);
    }
    
        public HolidayBalanceOverviewDto GetOverview(
        string userId,
        DateOnly? projectionDate = null)
    {
        var today = Today();
        var targetDate = projectionDate ?? today;   

        if (targetDate < today)
            throw new ValidationException(
                "Projection date cannot be in the past");

        var balances = new List<HolidayBalanceTypeOverviewDto>();

        foreach (var accountType in new[]
                 {
                     HolidayAccount.Statutory,
                     HolidayAccount.SixthWeek
                 })
        {
            // 1. Available entitlement today.
            var current = GetProjectedBalance(
                userId,
                accountType,
                today);

            // 2. Expected balance on the selected date.
            var projected = GetProjectedBalance(
                userId,
                accountType,
                targetDate);

            // 3. Accounts belonging to this employee and type.
            var accounts = db.HolidayAccounts
                .Where(a =>
                    a.UserId == userId &&
                    a.AccountType == accountType)
                .ToList();

            // 4. Entitlement earned but not yet usable.
            decimal earnedNotYetUsable = accounts
                .Where(a =>
                    a.EarningPeriodStart <= today &&
                    a.UsagePeriodStart > today)
                .Sum(a =>
                    holidayAccrualService.CalculateAccruedHours(
                        userId,
                        a,
                        today));

            // 5. Approved future holiday commitments.
            var accountIds = accounts
                .Select(a => a.HolidayAccountId)
                .ToList();

            decimal futureMovements = db.HolidayAccountEntries
                .Where(e =>
                    accountIds.Contains(e.HolidayAccountId) &&
                    e.EffectiveDate > today &&
                    e.EffectiveDate <= targetDate &&
                    (e.EntryType == "DEDUCTION" ||
                     e.EntryType == "REVERSAL"))
                .Select(e => e.Hours)
                .ToList()
                .Sum();

            // REVERSAL entries cancel corresponding deductions.
            decimal approvedFutureHours =
                Math.Max(0m, -futureMovements);

            balances.Add(new HolidayBalanceTypeOverviewDto(
                accountType,
                Math.Round(current.TotalHours, 2),
                Math.Round(earnedNotYetUsable, 2),
                Math.Round(approvedFutureHours, 2),
                Math.Round(projected.TotalHours, 2),
                current.Accounts,
                projected.Accounts
            ));
        }

        return new HolidayBalanceOverviewDto(
            userId,
            today,
            targetDate,
            balances);
    }
        
}
    