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
    WorkingScheduleService workingScheduleService,
    HolidayAccountService holidayAccountService)
{
    private static DateOnly Today()
    {
        var timezone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Copenhagen");

        var danishTime = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, timezone);

        return DateOnly.FromDateTime(danishTime);
    }

    private decimal GetAverageWeeklyHours(
        HolidayAccount account,
        DateOnly throughDate)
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

        var endDate = throughDate < account.EarningPeriodEnd
            ? throughDate
            : account.EarningPeriodEnd;

        if (startDate > endDate)
            return 0m;

        decimal weightedHours = 0m;
        int coveredDays = 0;

        foreach (var schedule in schedules)
        {
            var periodStart = schedule.ValidFrom > startDate
                ? schedule.ValidFrom
                : startDate;
            
            var scheduleEnd = schedule.ValidUntil ?? endDate;
            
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

        var today = Today();

        if (today > deadline)
            throw new ValidationException("The holiday transfer deadline has passed");
        
        // 4. Determine how much entitlement has actually been earned, without including future accrual
        var throughDate = today < account.EarningPeriodEnd
            ? today
            : account.EarningPeriodEnd;
        
        decimal earnedToDate = accrualService.CalculateAccruedHours(
            userId,
            account,
            throughDate);
        
        // 5. Retrieve the projected balance at the source account's normal usage deadline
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
        
        // 6. Reserve hours already requested for transfer
        decimal pendingHours = db.HolidayTransferRequests
            .Where(t =>
                t.SourceHolidayAccountId == sourceAccountId &&
                t.HolidayTransferRequestId != excludedTransferId &&
                t.Status == HolidayTransferRequest.Pending)
            .Select(t => t.RequestedHours)
            .ToList()
            .Sum();
        
        // 7. Remove future, unearned accrual
        decimal futureAccrual = Math.Max(
            0m,
            sourceProjection.EarnedHours - earnedToDate);
        
        decimal maximumHours = Math.Max(
            0m, 
            remainingHours - futureAccrual - pendingHours);
        
        // 8. Apply fifth-week restrictions 
        if (account.AccountType == HolidayAccount.Statutory)
        {
            decimal averageWeeklyHours = GetAverageWeeklyHours(
                account,
                throughDate);
            
            // Only entitlement actually earned is considered
            decimal earnedHours = Math.Round(
                earnedToDate,
                8);
            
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
        
        // 9. Check the organization's active policy
        var currentRules = globalRuleSetService
            .GetApplicableRulesSet(Today());

        // 10. Return the preview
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
    
    public List<HolidayTransferRequestDto> GetPendingTransfers()
    {
        return db.HolidayTransferRequests
            .Where(t => t.Status == HolidayTransferRequest.Pending)
            .OrderBy(t => t.CreatedAtUtc)
            .ToList()
            .Select(t => new HolidayTransferRequestDto(t))
            .ToList();
    }
    
    private void ValidateAccountant(string accountantId)
    {
        if (!db.Users.Any(u =>
                u.UserId == accountantId &&
                u.Role == UserRoles.Accountant))
        {
            throw new ValidationException("Accountant not found");
        }
    }
    
    public HolidayTransferRequestDto RejectTransfer(
        string transferId,
        string accountantId,
        RejectHolidayTransferRequestDto dto)
    {
        using var transaction = db.BeginTransaction();
        
        ValidateAccountant(accountantId);
        
        var transfer = db.HolidayTransferRequests
            .FirstOrDefault(t => t.HolidayTransferRequestId == transferId);

        if (transfer is null)
            throw new ValidationException("Holiday transfer request not found");

        if (transfer.Status != HolidayTransferRequest.Pending)
            throw new ValidationException("Only pending holiday transfers can be rejected");

        transfer.Status = HolidayCancellationRequest.Rejected;

        transfer.ReviewedByUserId = accountantId;
        transfer.ReviewedAtUtc = DateTime.UtcNow;
        transfer.ReviewComment = dto.ReviewComment?.Trim();

        db.Update(transfer);
        
        transaction.Commit();
        
        return new HolidayTransferRequestDto(transfer);
    }

    private HolidayAccount GetOrCreateDestinationAccount(HolidayAccount source)
    {
        if (source.UsagePeriodEnd == DateOnly.MaxValue)
            throw new ValidationException("Cannot determine the next holiday period");

        var targetDate = source.UsagePeriodEnd.AddDays(1);

        var candidates = holidayAccountService
            .GetProjectionAccounts(source.UserId, targetDate)
            .Where(a =>
                a.AccountType == source.AccountType &&
                a.EarningPeriodStart > source.EarningPeriodStart &&
                a.UsagePeriodEnd > source.UsagePeriodEnd)
            .OrderBy(a => a.EarningPeriodStart)
            .ToList();

        var destination = candidates.FirstOrDefault();

        if (destination is null)
            throw new ValidationException("No eligible destination holiday account found");
        
        // Reuse an existing account
        if (!string.IsNullOrEmpty(destination.HolidayAccountId)) 
            return destination;
        
        // Create the destination account identified by projection.
        destination.HolidayAccountId = Guid.NewGuid().ToString();

        db.Insert(destination);

        return destination;
    }

    public HolidayTransferRequestDto ApproveTransfer(
        string transferId,
        string accountantId,
        ApproveHolidayTransferRequestDto dto)
    {
        using var transaction = db.BeginTransaction();

        // 1. Validate Accountant
        ValidateAccountant(accountantId);

        // 2. Verify written agreement reference
        if (string.IsNullOrWhiteSpace(dto.WrittenAgreementReference))
            throw new ValidationException("A written agreement reference is required");

        // 3. Retrieve transfer request
        var transfer = db.HolidayTransferRequests
            .FirstOrDefault(t =>
                t.HolidayTransferRequestId == transferId);

        if (transfer is null)
            throw new ValidationException("Holiday transfer request not found");

        // 4. Only Pending transfers can be approved
        if (transfer.Status != HolidayTransferRequest.Pending)
            throw new ValidationException("Only pending holiday transfers can be approved");

        // 5. Prevent duplicate ledger posting
        if (db.HolidayAccountEntries.Any(e =>
                e.ReferenceId == transferId &&
                (e.EntryType == "TRANSFER_OUT" ||
                 e.EntryType == "TRANSFER_IN")))
        {
            throw new ValidationException("Holiday transfer ledger entries already exist");
        }

        // 6. Revalidate eligibility, excluding this Pending transfer
        var preview = PreviewTransfer(
            transfer.UserId,
            transfer.SourceHolidayAccountId,
            transfer.HolidayTransferRequestId);

        if (!preview.TransfersAllowed)
            throw new ValidationException("Holiday transfers are currently disabled");

        if (transfer.RequestedHours <= 0m ||
            transfer.RequestedHours > preview.MaximumTransferableHours)
        {
            throw new ValidationException("Requested hours exceed the transferable entitlement");
        }

        // 7. Retrieve source account
        var source = db.HolidayAccounts
            .FirstOrDefault(a =>
                a.HolidayAccountId == transfer.SourceHolidayAccountId &&
                a.UserId == transfer.UserId);

        if (source is null)
            throw new ValidationException("Source holiday account not found");

        if (source.AccountType != transfer.AccountType)
            throw new ValidationException("Holiday account type has changed");

        // 8. Identify destination
        var destination = GetOrCreateDestinationAccount(source);

        if (destination.HolidayAccountId == source.HolidayAccountId)
            throw new ValidationException("Source and destination accounts cannot be the same");

        // 9. Determine ledger effective dates.
        var today = Today();

        var sourceEffectiveDate =
            today <= source.UsagePeriodEnd
                ? today
                : source.UsagePeriodEnd;

        var destinationEffectiveDate =
            today > destination.UsagePeriodStart
                ? today
                : destination.UsagePeriodStart;

        // 10. Remove entitlement from source account.
        db.Insert(new HolidayAccountEntry
        {
            HolidayAccountEntryId = Guid.NewGuid().ToString(),
            HolidayAccountId = source.HolidayAccountId,
            EffectiveDate = sourceEffectiveDate,
            EntryType = "TRANSFER_OUT",
            Hours = -transfer.RequestedHours,
            ReferenceId = transfer.HolidayTransferRequestId,
            CreatedAtUtc = DateTime.UtcNow
        });

        // 11. Credit destination account.
        db.Insert(new HolidayAccountEntry
        {
            HolidayAccountEntryId = Guid.NewGuid().ToString(),
            HolidayAccountId = destination.HolidayAccountId,
            EffectiveDate = destinationEffectiveDate,
            EntryType = "TRANSFER_IN",
            Hours = transfer.RequestedHours,
            ReferenceId = transfer.HolidayTransferRequestId,
            CreatedAtUtc = DateTime.UtcNow
        });

        // 12. Record Accountant approval
        transfer.Status = HolidayTransferRequest.Approved;
        transfer.DestinationHolidayAccountId = destination.HolidayAccountId;
        transfer.WrittenAgreementReference = dto.WrittenAgreementReference.Trim();

        transfer.ReviewedByUserId = accountantId;
        transfer.ReviewedAtUtc = DateTime.UtcNow;
        transfer.ReviewComment = dto.ReviewComment?.Trim();

        db.Update(transfer);

        // 13. Commit together
        transaction.Commit();

        return new HolidayTransferRequestDto(transfer);
    }
}