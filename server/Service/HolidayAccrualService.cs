using System.ComponentModel.DataAnnotations;
using Infra;
using LinqToDB;
using Service.Security;
using Service.Utils;

namespace Service;

public class HolidayAccrualService(
    MyDatabaseConnection db,
    WorkingScheduleService workingScheduleService,
    GlobalRuleSetService globalRuleSetService,
    RulePresetService rulePresetService,
    HolidayAccountService holidayAccountService,
    UserRoleValidator userRoleValidator)
{
    private decimal CalculateBaseDailyAccrual(
        string userId, 
        string accountType, 
        DateOnly date)
    {
        if (accountType is not (HolidayAccount.Statutory or HolidayAccount.SixthWeek))
            throw new ValidationException("Invalid holiday account type");

        var rules = globalRuleSetService
            .GetApplicableRulesSet(date);

        if (accountType == HolidayAccount.SixthWeek)
        {
            var preset = rulePresetService
                .GetApplicablePreset(date);

            if (preset.RulePresetCode != RulePreset.KlSixthWeek)
                return 0m;
        }

        decimal weeklyHours = workingScheduleService.GetWeeklyHoursForDate(userId, date);
        
        int daysInMonth = DateTime.DaysInMonth(date.Year, date.Month);

        if (accountType == HolidayAccount.Statutory)
        {
            // Annual statutory entitlement in hours
            decimal annualHours = rules.StatutoryAnnualDays / 5m * weeklyHours;

            return annualHours / 12m / daysInMonth;
        }

        // Sixth-week entitlement, proportional to weekly hours 
        decimal sixthWeekAnnualHours = rules.SixthWeekAnnualHours * weeklyHours / rules.FullTimeWeeklyHours;

        return sixthWeekAnnualHours / 12m / daysInMonth;
    }

    public decimal CalculateAccruedHours(
        string userId, 
        string accountId, 
        DateOnly throughDate)
    {
        var account = db.HolidayAccounts
            .FirstOrDefault(a =>
                a.HolidayAccountId == accountId &&
                a.UserId == userId);

        if (account is null)
            throw new ValidationException("Holiday account not found");

        return CalculateAccruedHours(
            userId, account, throughDate);
    }

    public decimal CalculateAccruedHours(
        string userId,
        HolidayAccount account,
        DateOnly throughDate)
    {
        var firstSchedule = db.WorkingSchedules
            .Where(s => s.UserId == userId)
            .OrderBy(s => s.ValidFrom)
            .FirstOrDefault();

        if (firstSchedule is null)
            throw new ValidationException("Employee has no working schedule");

        var startDate = account.EarningPeriodStart;

        if (firstSchedule.ValidFrom > startDate)
            startDate = firstSchedule.ValidFrom;

        var endDate = throughDate;

        if (endDate > account.EarningPeriodEnd)
            endDate = account.EarningPeriodEnd;

        if (endDate < startDate)
            return 0m;

        decimal total = 0m;

        for (var date = startDate; date <= endDate; date = date.AddDays(1))
        {
            total += CalculateDailyAccrual(userId, account.AccountType, date);
        }

        return total;
    }

    public List<HolidayAccountEntryDto> PostCompletedMonth(string userId, DateOnly monthStart)
    {
        if (monthStart.Day != 1)
            throw new ValidationException("Month must begin on the first day");
        
        var monthEnd = monthStart.AddMonths(1).AddDays(-1);
        
        var timezone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Copenhagen");
        
        var danishTime = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, timezone);
        
        var today = DateOnly.FromDateTime(danishTime);
        
        if (monthEnd >= today)
            throw new ValidationException("Only completed months can be posted");
        
        userRoleValidator.EnsureEmployee(userId);
        
        var firstSchedule = db.WorkingSchedules
            .Where(s => s.UserId == userId)
            .OrderBy(s => s.ValidFrom)
            .FirstOrDefault();
        
        if (firstSchedule is null)
            throw new ValidationException("Employee has no working schedule");
        
        if (monthEnd < firstSchedule.ValidFrom)
            return [];

        var startDate = monthStart;

        if (startDate < firstSchedule.ValidFrom)
            startDate = firstSchedule.ValidFrom;

        var totals = new Dictionary<string, (decimal Hours, DateOnly LastDate)>();

        using var transaction = db.BeginTransaction();

        for (var date = startDate; 
             date <= monthEnd; 
             date = date.AddDays(1))
        {
            holidayAccountService.EnsureAccountsForDate(userId, date);

            foreach (var accountType in new[] { 
                         HolidayAccount.Statutory,
                         HolidayAccount.SixthWeek
                     })
            {
                decimal hours = CalculateDailyAccrual(userId, accountType, date);
                
                if (hours == 0m)
                    continue;

                var account = db.HolidayAccounts
                    .FirstOrDefault(a =>
                        a.UserId == userId &&
                        a.AccountType == accountType &&
                        a.EarningPeriodStart <= date &&
                        a.EarningPeriodEnd >= date);

                if (account is null)
                    throw new ValidationException("Required holiday account not found");

                var previous = totals.GetValueOrDefault(account.HolidayAccountId);

                totals[account.HolidayAccountId] = (
                    previous.Hours + hours, 
                    date);
            }
        }

        var createdEntries = new List<HolidayAccountEntryDto>();

        string reference = $"ACCRUAL:{monthStart:yyyy-MM}";

        foreach (var (accountId, value) in totals)
        {
            bool alreadyPosted = db.HolidayAccountEntries.Any(e =>
                e.HolidayAccountId == accountId &&
                e.EntryType == HolidayAccountEntry.Accrual &&
                e.ReferenceId == reference);
            
            if (alreadyPosted)
                continue;

            var entry = new HolidayAccountEntry
            {
                HolidayAccountEntryId = Guid.NewGuid().ToString(),
                HolidayAccountId = accountId,
                EffectiveDate = value.LastDate,
                EntryType = HolidayAccountEntry.Accrual,
                Hours = value.Hours,
                ReferenceId = reference,
                CreatedAtUtc = DateTime.UtcNow,
            };

            db.Insert(entry);

            createdEntries.Add(new HolidayAccountEntryDto(entry));
        }
        
        transaction.Commit();
        
        return createdEntries;
    }

    private decimal GetAccrualEligibleFraction(
        string userId,
        DateOnly date)
    {
        var absence = db.EmployeeAbsences
            .FirstOrDefault(a =>
                a.UserId == userId &&
                a.StartDate <= date &&
                a.EndDate >= date);
        
        // No absence or an accrual-eligible absence
        if (absence is null || absence.AccrualEligible)
            return 1m;
        
        // Full-day non-accrual absence
        if (!absence.AbsentHours.HasValue)
            return 0m;
        
        // Partial-day non-accrual absence
        decimal scheduledHours = workingScheduleService.GetScheduledHoursForDate(
            userId,
            date);

        if (scheduledHours <= 0m)
            throw new ValidationException("Cannot calculate partial absence for a non-working day");
        
        decimal workedHours = scheduledHours - absence.AbsentHours.Value;
        
        return workedHours / scheduledHours;
    }

    private decimal CalculateDailyAccrual(
        string userId,
        string accountType,
        DateOnly date)
    {
        decimal baseAccrual = CalculateBaseDailyAccrual(
            userId,
            accountType,
            date);
        
        decimal eligibleFraction = GetAccrualEligibleFraction(
            userId,
            date);
        
        return baseAccrual * eligibleFraction;
    }

    public void AdjustPostedAccrualForAbsence(EmployeeAbsence absence)
    {
        // Paid sickness does not reduce accrual.
        if (absence.AccrualEligible)
            return;

        var firstMonth = new DateOnly(
            absence.StartDate.Year,
            absence.StartDate.Month,
            1);

        var lastMonth = new DateOnly(
            absence.EndDate.Year,
            absence.EndDate.Month,
            1);

        for (var month = firstMonth; month <= lastMonth; month = month.AddMonths(1))
        {
            var monthEnd = month.AddMonths(1).AddDays(-1);

            string accrualReference = $"ACCRUAL:{month:yyyy-MM}";

            string adjustmentReference = $"ABSENCE:{absence.EmployeeAbsenceId}:{month:yyyy-MM}";

            var accounts = db.HolidayAccounts
                .Where(a =>
                    a.UserId == absence.UserId &&
                    a.EarningPeriodStart <= monthEnd &&
                    a.EarningPeriodEnd >= month)
                .ToList();

            foreach (var account in accounts)
            {
                // Only adjust months already posted.
                var postedAccrual = db.HolidayAccountEntries
                    .FirstOrDefault(e =>
                        e.HolidayAccountId == account.HolidayAccountId &&
                        e.EntryType == HolidayAccountEntry.Accrual &&
                        e.ReferenceId == accrualReference);

                if (postedAccrual is null)
                    continue;

                // Prevent repeated adjustments.
                bool alreadyAdjusted = db.HolidayAccountEntries
                    .Any(e =>
                        e.HolidayAccountId == account.HolidayAccountId &&
                        e.EntryType == HolidayAccountEntry.AccrualAdjustment &&
                        e.ReferenceId == adjustmentReference);

                if (alreadyAdjusted)
                    continue;

                var startDate = new[]
                {
                    month,
                    account.EarningPeriodStart,
                    absence.StartDate
                }.Max();

                var endDate = new[]
                {
                    monthEnd,
                    account.EarningPeriodEnd,
                    absence.EndDate
                }.Min();

                if (startDate > endDate)
                    continue;

                decimal reduction = 0m;

                for (var date = startDate; date <= endDate; date = date.AddDays(1))
                {
                    decimal baseAccrual =
                        CalculateBaseDailyAccrual(
                            absence.UserId,
                            account.AccountType,
                            date);

                    decimal eligibleFraction =
                        GetAccrualEligibleFraction(
                            absence.UserId,
                            date);

                    reduction += baseAccrual *
                        (1m - eligibleFraction);
                }

                if (reduction <= 0m)
                    continue;

                db.Insert(new HolidayAccountEntry
                {
                    HolidayAccountEntryId = Guid.NewGuid().ToString(),
                    HolidayAccountId = account.HolidayAccountId,
                    EffectiveDate = postedAccrual.EffectiveDate,
                    EntryType = HolidayAccountEntry.AccrualAdjustment,
                    Hours = -reduction,
                    ReferenceId = adjustmentReference,
                    CreatedAtUtc = DateTime.UtcNow
                });
            }
        }
    }
}