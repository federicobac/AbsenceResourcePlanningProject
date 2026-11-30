using System.ComponentModel.DataAnnotations;
using Infra;
using LinqToDB;
using Service.RequestDtos;
using Service.Security;

namespace Service;

public class HolidayTransferService(
    MyDatabaseConnection db,
    GlobalRuleSetService globalRuleSetService,
    HolidayBalanceProjectionService projectionService,
    HolidayAccrualService accrualService,
    WorkingScheduleService workingScheduleService)
{
    private static DateOnly Today()
    {
        var timezone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Copenhagen");

        var danishTime = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, timezone);

        return DateOnly.FromDateTime(danishTime);
    }

    private decimal GetAverageWeeklyHours(HolidayAccount account)
    {
        var schedules = db.WorkingSchedules
            .Where(s => s.UserId == account.UserId)
            .OrderBy(s => s.ValidFrom)
            .ToList();

        if (schedules.Count == 0)
            throw new ValidationException("Employee has no working schedule");

        var firstEmploymentDate = schedules[0].ValidFrom;

        var startDate = account.EarningPeriodStart;

        if (firstEmploymentDate > startDate)
            startDate = firstEmploymentDate;

        var endDate = account.EarningPeriodEnd;

        if (startDate > endDate)
            return 0m;

        decimal weightedHours = 0m;
        int coveredDays = 0;

        foreach (var schedule in schedules)
        {
            var periodStart = schedule.ValidFrom > startDate
                ? schedule.ValidFrom
                : startDate;
            
            var scheduleEnd = schedule.ValidUntil??endDate;
            
            var periodEnd = scheduleEnd < endDate
                ? scheduleEnd
                : endDate;

            if (periodStart > periodEnd)
                continue;

            int days = periodEnd.DayNumber - periodStart.DayNumber +1;
            
            decimal weeklyHours = workingScheduleService.GetWeeklyHoursForDate(
                account.UserId,
                periodStart);
            
            weightedHours += weeklyHours * days;
            coveredDays += days;
        }

        int expectedDays = endDate.DayNumber - startDate.DayNumber + 1;

        if (coveredDays != expectedDays)
            throw new ValidationException("Working schedule history is incomplete");
        
        return weightedHours / coveredDays;
    }

    private DateOnly GetTransferDeadline(HolidayAccount account)
    {
        var rules = globalRuleSetService
            .GetApplicableRulesSet(account.UsagePeriodEnd);

        int month;
        int day;

        if (account.AccountType == HolidayAccount.Statutory)
        {
            month = rules.FifthWeekTransferDeadlineMonth;
            day = rules.FifthWeekTransferDeadlineDay;
        }
        else if (account.AccountType == HolidayAccount.SixthWeek)
        {
            month = rules.SixthWeekTransferDeadlineMonth;
            day = rules.SixthWeekTransferDeadlineDay;
        }
        else
        {
            throw new ValidationException("Invalid holiday account type");
        }

        var deadline = new DateOnly(
            account.UsagePeriodEnd.Year,
            month,
            day);

        if (deadline < account.UsagePeriodEnd)
            deadline = deadline.AddYears(1);

        return deadline;
    }

    public HolidayTransferPreviewDto PreviewTransfer(
        string userId,
        string sourceAccountId,
        string? excludedTransferId = null)
    {
        // 1. Validate employee
        if (!db.Users.Any(u =>
                u.UserId == userId &&
                u.Role == UserRoles.Employee))
        {
            throw new ValidationException("Employee not found");
        }
        
        // 2. Retrieve source account
        var account = db.HolidayAccounts
            .FirstOrDefault(a =>
                a.HolidayAccountId == sourceAccountId &&
                a.UserId == userId);

        if (account is null)
            throw new ValidationException("Holiday account not found");
        
        // 3. Check agreement deadline
        var deadline = GetTransferDeadline(account);

        if (Today() > deadline)
            throw new ValidationException("The holiday transfer deadline has passed");
        
        // 4. Retrieve the projected balance at the source account's normal usage deadline
        var projection = projectionService.GetProjectedBalance(
            userId,
            account.AccountType,
            account.UsagePeriodEnd);

        var sourceProjection = projection.Accounts
            .FirstOrDefault(a =>
                a.EarningPeriodStart == account.EarningPeriodStart &&
                a.EarningPeriodEnd == account.EarningPeriodEnd);

        if (sourceProjection is null)
            throw new ValidationException("Cannot determine source account balance");

        decimal remainingHours = Math.Max(
            0m, 
            sourceProjection.BalanceHours);
        
        // 5. Reserve hours already requested for transfer
        decimal pendingHours = db.HolidayTransferRequests
            .Where(t =>
                t.SourceHolidayAccountId == sourceAccountId &&
                t.HolidayTransferRequestId != excludedTransferId &&
                t.Status == HolidayTransferRequest.Pending)
            .Select(t => t.RequestedHours)
            .ToList()
            .Sum();
        
        decimal maximumHours = Math.Max(
            0m, 
            remainingHours - pendingHours);
        
        // 6. Apply fifth-week restrictions 
        if (account.AccountType == HolidayAccount.Statutory)
        {
            decimal averageWeeklyHours = GetAverageWeeklyHours(account);

            decimal earnedHours = accrualService.CalculateAccruedHours(
                userId,
                account,
                account.EarningPeriodEnd);
            
            // Normalize calculation precision
            earnedHours = Math.Round(earnedHours, 8);
            
            //First 4 weeks are not transferable through the ordinary 5th week mechanism
            decimal protectedHours = averageWeeklyHours * 4m;
            
            decimal earnedBeyondFourWeeks = Math.Max(
                0m, 
                earnedHours - protectedHours);
            
            // At most one working week 
            decimal statutoryMaximum = Math.Min(
                averageWeeklyHours,
                earnedBeyondFourWeeks);
            
            // Previous approved transfer also count against the same fifth-week limit
            decimal alreadyTransferred = db.HolidayTransferRequests
                .Where(t =>
                    t.SourceHolidayAccountId == sourceAccountId &&
                    t.Status == HolidayTransferRequest.Approved)
                .Select(t => t.RequestedHours)
                .ToList()
                .Sum();

            statutoryMaximum = Math.Max(
                0m,
                statutoryMaximum - alreadyTransferred - pendingHours);

            maximumHours = Math.Min(maximumHours, statutoryMaximum);
        }
        
        // 7. Check the organization's active policy
        var currentRules = globalRuleSetService
            .GetApplicableRulesSet(Today());

        return new HolidayTransferPreviewDto(
            sourceAccountId,
            account.AccountType,
            deadline,
            Math.Round(remainingHours, 2),
            Math.Round(maximumHours, 2),
            currentRules.HolidayTransfersAllowed);
    }

    public HolidayTransferRequestDto CreateTransferRequest(
        string userId,
        CreateHolidayTransferRequestRequestDto dto)
    {
        using var transaction = db.BeginTransaction();
        
        // Validate the requested amount
        if (dto.RequestedHours <= 0m)
            throw new ValidationException("Requested hours must be greater than zero");

        if (decimal.Round(dto.RequestedHours, 2) != dto.RequestedHours)
            throw new ValidationException("Requested hours cannot exceed two decimal places");
        
        // Prevent multiple pending transfers from the same account
        bool alreadyPending = db.HolidayTransferRequests.Any(t =>
            t.UserId == userId &&
            t.SourceHolidayAccountId == dto.SourceHolidayAccountId &&
            t.Status == HolidayTransferRequest.Pending);

        if (alreadyPending)
            throw new ValidationException("A transfer request is already pending for this account");
        
        // Reuse the eligibility calculation
        var preview = PreviewTransfer(
            userId,
            dto.SourceHolidayAccountId);
        
        // Company policy
        if (!preview.TransfersAllowed)
            throw new ValidationException("Holiday transfers are currently disabled");
        
        // Available transferable entitlement
        if (dto.RequestedHours > preview.MaximumTransferableHours)
            throw new ValidationException("Requested hours exceed the transferable entitlement");
        
        // Create pending request
        var transfer = new HolidayTransferRequest
        {
            HolidayTransferRequestId = Guid.NewGuid().ToString(),
            UserId = userId,
            SourceHolidayAccountId = dto.SourceHolidayAccountId,
            AccountType = preview.AccountType,
            DestinationHolidayAccountId = null,
            RequestedHours = dto.RequestedHours,
            Reason = dto.Reason?.Trim(),
            Status = HolidayTransferRequest.Pending,
            CreatedAtUtc = DateTime.UtcNow,
            WrittenAgreementReference = null,
            
            ReviewedByUserId = null,
            ReviewedAtUtc = null,
            ReviewComment = null
        };

        db.Insert(transfer);
        
        transaction.Commit();

        return new HolidayTransferRequestDto(transfer);
    }

    public List<HolidayTransferRequestDto> GetMyTransfers(string userId)
    {
        return db.HolidayTransferRequests
            .Where(t => t.UserId == userId)
            .OrderByDescending(t => t.CreatedAtUtc)
            .ToList()
            .Select(t => new HolidayTransferRequestDto(t))
            .ToList();
    }
}