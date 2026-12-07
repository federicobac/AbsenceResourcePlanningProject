using System.ComponentModel.DataAnnotations;
using Infra;
using LinqToDB;
using Service.RequestDtos;
using Service.Utils;

namespace Service;

public class HolidayRequestService(
    MyDatabaseConnection db,
    HolidayDeductionService deductionService,
    HolidayBalanceProjectionService projectionService,
    GlobalRuleSetService globalRuleSetService,
    WorkingScheduleService workingScheduleService,
    HolidayDateService holidayDateService,
    HolidayAccountService holidayAccountService,
    UserRoleValidator userRoleValidator)
{
    private async Task EnsureRequestHolidaysAsync(
        DateOnly startDate,
        DateOnly endDate)
    {
        ValidateDates(startDate, endDate);

        var throughDate = endDate.AddYears(2);

        if (throughDate > DanishDate.MaxHolidayDate)
            throughDate = DanishDate.MaxHolidayDate;

        await holidayDateService.EnsurePublicHolidaysAsync(
            startDate,
            throughDate);
    }
    
    private static void ValidateDates(DateOnly startDate, DateOnly endDate)
    {
        if (startDate == default || endDate == default) 
            throw new ValidationException("Start and end dates are required");
        
        if (endDate < startDate)
            throw new ValidationException("End date cannot be before start date");

        if (startDate < DanishDate.Today())
            throw new ValidationException("Holiday requests cannot start in the past");
        
        DanishDate.ValidateHolidayDate(endDate);
    }

    private void ValidateNoOverlap(
        string userId, 
        DateOnly startDate, 
        DateOnly endDate,
        string? excludedRequestId = null)
    {
        bool overlaps = db.HolidayRequests.Any(r => 
            r.UserId == userId &&
            r.HolidayRequestId != excludedRequestId &&
            (r.Status == HolidayRequest.Pending || r.Status == HolidayRequest.Approved) &&
            r.StartDate <= endDate && r.EndDate >= startDate);

        if (overlaps)
            throw new ValidationException("An existing holiday request overlaps these dates");
    }
    
    public async Task<HolidayDeductionPreviewDto> PreviewRequestAsync(
        string userId,
        CreateHolidayRequestRequestDto dto)
    {
        await EnsureRequestHolidaysAsync(dto.StartDate, dto.EndDate);

        return PreviewRequest(userId, dto);
    }

    public async Task<HolidayFundingPreviewDto> PreviewFundingAsync(
        string userId,
        CreateHolidayRequestRequestDto dto)
    {
        await EnsureRequestHolidaysAsync(dto.StartDate, dto.EndDate);

        return PreviewFunding(userId, dto);
    }

    public async Task<HolidayRequestDto> CreateRequestAsync(
        string userId,
        CreateHolidayRequestRequestDto dto)
    {
        await EnsureRequestHolidaysAsync(dto.StartDate, dto.EndDate);

        return CreateRequest(userId, dto);
    }

    public async Task<HolidayRequestDto> ApproveRequestAsync(
        string requestId,
        string accountantId,
        ApproveHolidayRequestRequestDto dto)
    {
        userRoleValidator.EnsureAccountant(accountantId);

        var request = db.HolidayRequests
            .FirstOrDefault(r => r.HolidayRequestId == requestId);

        if (request is null)
            throw new ValidationException("Holiday request not found");

        await EnsureRequestHolidaysAsync(
            request.StartDate,
            request.EndDate);

        return ApproveRequest(requestId, accountantId, dto);
    }
    
    public async Task<HolidayFundingPreviewDto> GetPendingRequestFundingAsync(
        string requestId,
        string accountantId)
    {
        userRoleValidator.EnsureAccountant(accountantId);

        var request = db.HolidayRequests
            .FirstOrDefault(r => r.HolidayRequestId == requestId);

        if (request is null)
            throw new ValidationException("Holiday request not found");

        if (request.Status != HolidayRequest.Pending)
            throw new ValidationException("Only pending requests can be reviewed");

        await EnsureRequestHolidaysAsync(
            request.StartDate,
            request.EndDate);

        var requestDto = new CreateHolidayRequestRequestDto
        {
            AccountType = request.AccountType,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            Comment = request.Comment
        };

        var funding = EvaluateFunding(
            request.UserId,
            requestDto,
            request.HolidayRequestId).Preview;

        if (funding.Deduction.TotalHours != request.RequestedHours)
            throw new ValidationException(
                "The requested holiday hours have changed. The employee must submit a new request.");

        return funding;
    }

    private HolidayDeductionPreviewDto PreviewRequest(
        string userId,
        CreateHolidayRequestRequestDto dto,
        string? excludedRequestId = null)
    {
        // Validate employee
        userRoleValidator.EnsureEmployee(userId);
        
        // Validate request
        HolidayAccountTypeValidator.EnsureValid(dto.AccountType);
        ValidateDates(dto.StartDate, dto.EndDate);
        ValidateNoOverlap(
            userId, 
            dto.StartDate, 
            dto.EndDate,
            excludedRequestId);
        
        // Calculate requested hours
        return deductionService.PreviewDeduction(userId, dto.StartDate, dto.EndDate);
    }

    private decimal GetDebtLimitHours(string userId, DateOnly date)
    {
        var rules = globalRuleSetService
            .GetApplicableRulesSet(date);

        int maxDays = rules.MaxStatutoryDebtDays;

        if (maxDays == 0)
            return 0m;

        decimal totalHours = 0m;
        int countedDays = 0;

        var currentDate = date;
        
        // Search upcoming scheduled working days
        for (int i = 0; 
             i < 366 && countedDays < maxDays && currentDate <= DanishDate.MaxHolidayDate; 
             i++)
        {
            if (!holidayDateService.IsNonWorkingDay(currentDate))
            {
                decimal hours = workingScheduleService
                    .GetScheduledHoursForDate(userId, currentDate);

                if (hours > 0)
                {
                    totalHours += hours;
                    countedDays++;
                }
            }
            
            currentDate = currentDate.AddDays(1);
        }

        if (countedDays < maxDays)
            throw new ValidationException("Cannot determine the permitted holiday " +
                                          "debt from the working schedule");
        
        return totalHours;
    }

    // PlannedHolidayDay represents one chargeable holiday date
    private record PlannedHolidayDay(
        DateOnly Date,
        decimal Hours,
        bool IsNewRequest);

    // SimulatedDeduction records which earning-period account would fund a particular day
    private record SimulatedDeduction(
        DateOnly Date,
        DateOnly EarningPeriodStart,
        decimal Hours,
        bool IsNewRequest);
    
    private record FundingCalculation(
        HolidayFundingPreviewDto Preview,
        List<SimulatedDeduction> NewAllocations);

    private FundingCalculation EvaluateFunding(
        string userId,
        CreateHolidayRequestRequestDto dto,
        string? excludedRequestId = null)
    {
        // Reuse our existing validation and deduction calculation
        var deduction = PreviewRequest(userId, dto, excludedRequestId);

        var plannedDays = deduction.Days
            .Select(d => new PlannedHolidayDay(
                d.Date,
                d.Hours,
                true))
            .ToList();

        // Determine how far we need to project
        DateOnly horizon = dto.EndDate;

        if (dto.AccountType == HolidayAccount.Statutory)
        {
            foreach (var day in deduction.Days)
            {
                var projection = projectionService.GetProjectedBalance(
                    userId,
                    dto.AccountType,
                    day.Date);

                var earningAccount = projection.Accounts
                    .FirstOrDefault(a =>
                        a.EarningPeriodStart <= day.Date &&
                        a.EarningPeriodEnd >= day.Date);

                if (earningAccount is null)
                    throw new ValidationException(
                        $"No statutory earning account found for {day.Date}");

                if (earningAccount.UsagePeriodEnd > horizon)
                    horizon = earningAccount.UsagePeriodEnd;
            }
        }

        // Include existing approved requests
        var approvedRequests = db.HolidayRequests
            .Where(r =>
                r.UserId == userId &&
                r.AccountType == dto.AccountType &&
                r.Status == HolidayRequest.Approved &&
                r.StartDate <= horizon)
            .ToList();

        foreach (var request in approvedRequests)
        {
            // Approved requests already posted to the ledger
            // are included by HolidayBalanceProjectionService
            bool posted = db.HolidayAccountEntries.Any(e =>
                e.ReferenceId == request.HolidayRequestId &&
                e.EntryType == HolidayAccountEntry.Deduction);

            if (posted)
                continue;

            var approvedDeduction = deductionService.PreviewDeduction(
                userId,
                request.StartDate,
                request.EndDate);

            plannedDays.AddRange(
                approvedDeduction.Days
                    .Where(d => d.Date <= horizon)
                    .Select(d => new PlannedHolidayDay(
                        d.Date,
                        d.Hours,
                        false)));
        }

        // Keep simulated deductions separate from persisted ledger entries
        var allocations = new List<SimulatedDeduction>();

        decimal Spent(DateOnly earningStart, DateOnly throughDate)
        {
            return allocations
                .Where(a =>
                    a.EarningPeriodStart == earningStart &&
                    a.Date <= throughDate)
                .Sum(a => a.Hours);
        }

        bool requiresDebt = false;
        decimal peakDebtHours = 0m;
        decimal debtLimitHours = 0m;

        var recoveryPeriods = new Dictionary<DateOnly, DateOnly>();

        // Process all chargeable dates chronologically
        foreach (var day in plannedDays.OrderBy(d => d.Date))
        {
            var projection = projectionService.GetProjectedBalance(
                userId,
                dto.AccountType,
                day.Date);

            decimal remaining = day.Hours;

            // Consume eligible entitlement, earliest expiry first
            foreach (var account in projection.Accounts
                         .OrderBy(a => a.UsagePeriodEnd))
            {
                decimal available = account.BalanceHours -
                                    Spent(account.EarningPeriodStart, day.Date);

                if (available <= 0)
                    continue;

                decimal consumed = Math.Min(remaining, available);

                allocations.Add(new SimulatedDeduction(
                    day.Date,
                    account.EarningPeriodStart,
                    consumed,
                    day.IsNewRequest));

                remaining -= consumed;

                if (remaining == 0)
                    break;
            }

            if (remaining <= 0)
                continue;

            // Sixth-week holiday cannot use debt
            if (dto.AccountType == HolidayAccount.SixthWeek)
                throw new ValidationException(
                    $"Insufficient sixth-week holiday hours on {day.Date}");

            // Debt must belong to the earning period active on this date
            var currentAccount = projection.Accounts
                .FirstOrDefault(a =>
                    a.EarningPeriodStart <= day.Date &&
                    a.EarningPeriodEnd >= day.Date);

            if (currentAccount is null)
                throw new ValidationException(
                    $"No statutory earning account found for {day.Date}");

            allocations.Add(new SimulatedDeduction(
                day.Date,
                currentAccount.EarningPeriodStart,
                remaining,
                day.IsNewRequest));

            decimal balanceAfterDebt = currentAccount.BalanceHours - Spent(currentAccount.EarningPeriodStart, day.Date);

            decimal currentDebt = Math.Max(0m, -balanceAfterDebt);

            decimal permittedDebt = GetDebtLimitHours(userId, day.Date);

            if (currentDebt > permittedDebt)
                throw new ValidationException($"Statutory holiday debt exceeds the permitted limit on {day.Date}");

            requiresDebt = true;

            if (currentDebt > peakDebtHours)
            {
                peakDebtHours = currentDebt;
                debtLimitHours = permittedDebt;
            }

            recoveryPeriods[currentAccount.EarningPeriodStart] =
                currentAccount.EarningPeriodEnd;
        }
        
        // Check future approved deductions already stored in the ledger
        var postedDates =
            (from entry in db.HolidayAccountEntries
             join account in db.HolidayAccounts
                 on entry.HolidayAccountId equals account.HolidayAccountId
             where account.UserId == userId
                   && account.AccountType == dto.AccountType
                   && entry.EntryType == HolidayAccountEntry.Deduction
                   && entry.EffectiveDate >= dto.StartDate
                   && entry.EffectiveDate <= horizon
             select entry.EffectiveDate)
            .Distinct()
            .ToList();

        var datesToCheck = postedDates
            .Concat(deduction.Days.Select(d => d.Date))
            .Distinct()
            .OrderBy(d => d);

        foreach (var date in datesToCheck)
        {
            var projection = projectionService.GetProjectedBalance(
                userId,
                dto.AccountType,
                date);

            foreach (var account in projection.Accounts)
            {
                decimal balance = account.BalanceHours -
                    Spent(account.EarningPeriodStart, date);

                if (balance >= 0)
                    continue;

                // Sixth-week accounts cannot have a negative balance
                if (dto.AccountType == HolidayAccount.SixthWeek)
                    throw new ValidationException($"Insufficient sixth-week holiday hours on {date}");

                // Statutory debt must belong to the earning period active when the debt occurs
                if (date < account.EarningPeriodStart ||
                    date > account.EarningPeriodEnd)
                {
                    throw new ValidationException($"Statutory holiday account cannot remain negative on {date}");
                }

                decimal debt = -balance;

                decimal limit = GetDebtLimitHours(userId, date);

                if (debt > limit)
                    throw new ValidationException($"Statutory holiday debt exceeds the permitted limit on {date}");

                requiresDebt = true;

                if (debt > peakDebtHours)
                {
                    peakDebtHours = debt;
                    debtLimitHours = limit;
                }

                recoveryPeriods[account.EarningPeriodStart] =
                    account.EarningPeriodEnd;
            }
        }

        // Check that all simulated debt is recovered by
        // the end of its corresponding statutory earning period.
        var recoveries = new List<HolidayDebtRecoveryDto>();

        foreach (var (earningStart, recoveryDate) in recoveryPeriods)
        {
            var projection = projectionService.GetProjectedBalance(
                userId,
                HolidayAccount.Statutory,
                recoveryDate);

            var account = projection.Accounts
                .FirstOrDefault(a =>
                    a.EarningPeriodStart == earningStart);

            if (account is null)
                throw new ValidationException("Cannot determine the statutory debt recovery balance");

            decimal recoveryBalance = account.BalanceHours -
                                      Spent(earningStart, recoveryDate);

            if (recoveryBalance < 0)
                throw new ValidationException($"Statutory holiday debt must be repaid by {recoveryDate}");

            recoveries.Add(new HolidayDebtRecoveryDto(
                recoveryDate,
                recoveryBalance));
        }

        // Recalculate the balance at the end of the requested holiday.
        var finalProjection = projectionService.GetProjectedBalance(
            userId,
            dto.AccountType,
            dto.EndDate);

        decimal finalBalance = finalProjection.Accounts.Sum(a =>
            a.BalanceHours - Spent(a.EarningPeriodStart, dto.EndDate));

        var preview = new HolidayFundingPreviewDto(
            deduction,
            finalBalance,
            requiresDebt,
            peakDebtHours,
            debtLimitHours,
            recoveries);

        return new FundingCalculation(
            preview,
            allocations
                .Where(a => a.IsNewRequest)
                .ToList());
    }
    
    private HolidayFundingPreviewDto PreviewFunding(
        string userId,
        CreateHolidayRequestRequestDto dto)
    {
        return EvaluateFunding(userId, dto).Preview;
    }

    private HolidayRequestDto CreateRequest(
        string userId,
        CreateHolidayRequestRequestDto dto)
    {
        using var transaction = db.BeginTransaction();
        
        // Run all existing validations
        var funding = PreviewFunding(userId, dto);

        var request = new HolidayRequest
        {
            HolidayRequestId = Guid.NewGuid().ToString(),
            UserId = userId,
            AccountType = dto.AccountType,

            StartDate = dto.StartDate,
            EndDate = dto.EndDate,

            RequestedHours = funding.Deduction.TotalHours,
            Status = HolidayRequest.Pending,
            Comment = dto.Comment,
            CreatedAtUtc = DateTime.UtcNow,

            ReviewedByUserId = null,
            ReviewedAtUtc = null,
            ReviewComment = null
        };
        
        db.Insert(request);
        
        transaction.Commit();
        
        return new HolidayRequestDto(request);
    }

    public List<HolidayRequestDto> GetMyRequests(string userId)
    {
        userRoleValidator.EnsureEmployee(userId);

        return db.HolidayRequests
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.CreatedAtUtc)
            .ThenByDescending(r => r.StartDate)
            .ToList()
            .Select(r => new HolidayRequestDto(r))
            .ToList();
    }

    public List<HolidayRequestDto> GetPendingRequests()
    {
        return db.HolidayRequests
            .Where(r => r.Status == HolidayRequest.Pending)
            .LoadWith(r => r.Employee)
            .OrderBy(r => r.CreatedAtUtc)
            .ToList()
            .Select(r => new HolidayRequestDto(r)
            {
                EmployeeUsername = r.Employee.Username,
            })
            .ToList();
    }

    public HolidayRequestDto RejectRequest(
        string requestId,
        string accountantId,
        RejectHolidayRequestRequestDto dto)
    {
        using var transaction = db.BeginTransaction();
        
        // Validate Accountant
        userRoleValidator.EnsureAccountant(accountantId);
        
        // Retrieve the holiday request
        var request = db.HolidayRequests
            .FirstOrDefault(r => r.HolidayRequestId == requestId);

        if (request is null)
            throw new ValidationException("Holiday request not found");
        
        // Only pending requests can be retrieved
        if (request.Status != HolidayRequest.Pending)
            throw new ValidationException("Only pending holiday requests can be rejected");
        
        // Record the rejection
        request.Status = HolidayRequest.Rejected;

        request.ReviewedByUserId = accountantId;
        request.ReviewedAtUtc = DateTime.UtcNow;

        request.ReviewComment = dto.ReviewComment?.Trim();
        
        db.Update(request);
        
        transaction.Commit();
        
        return new HolidayRequestDto(request);
    }

    private string GetOrCreateAllocationAccount(
        string userId,
        string accountType,
        DateOnly earningPeriodStart,
        DateOnly holidayDate)
    {
        var account = holidayAccountService
            .GetProjectionAccounts(userId, holidayDate)
            .FirstOrDefault(a =>
                a.AccountType == accountType &&
                a.EarningPeriodStart == earningPeriodStart &&
                a.UsagePeriodStart <= holidayDate &&
                a.UsagePeriodEnd >= holidayDate);

        if (account is null)
            throw new ValidationException($"No eligible holiday account found for {holidayDate}");
        
        // Existing account
        if (!string.IsNullOrEmpty(account.HolidayAccountId))
            return account.HolidayAccountId;
        
        // The projection identified a future account that hasn't been persisted yet
        var newAccount = new HolidayAccount
        {
            HolidayAccountId = Guid.NewGuid().ToString(),
            UserId = userId,
            AccountType = account.AccountType,

            EarningPeriodStart = account.EarningPeriodStart,
            EarningPeriodEnd = account.EarningPeriodEnd,

            UsagePeriodStart = account.UsagePeriodStart,
            UsagePeriodEnd = account.UsagePeriodEnd
        };

        db.Insert(newAccount);
        
        return newAccount.HolidayAccountId;
    }

    private HolidayRequestDto ApproveRequest(
        string requestId,
        string accountantId,
        ApproveHolidayRequestRequestDto dto)
    {
        using var transaction = db.BeginTransaction();

        // 1. Validate Accountant
        userRoleValidator.EnsureAccountant(accountantId);

        // 2. Retrieve request
        var request = db.HolidayRequests
            .FirstOrDefault(r =>
                r.HolidayRequestId == requestId);

        if (request is null)
            throw new ValidationException("Holiday request not found");

        // 3. Only Pending requests can be approved
        if (request.Status != HolidayRequest.Pending)
            throw new ValidationException("Only pending holiday requests can be approved");

        // 4. Prevent duplicate ledger posting
        if (db.HolidayAccountEntries.Any(e =>
                e.ReferenceId == request.HolidayRequestId &&
                e.EntryType == HolidayAccountEntry.Deduction))
        {
            throw new ValidationException("Holiday deductions have already been recorded");
        }

        // 5. Reconstruct the original Employee request
        var requestDto = new CreateHolidayRequestRequestDto
        {
            AccountType = request.AccountType,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            Comment = request.Comment
        };

        // 6. Revalidate funding, excluding this request from the overlap check
        var calculation = EvaluateFunding(
            request.UserId,
            requestDto,
            request.HolidayRequestId);

        var funding = calculation.Preview;

        // 7. Prevent silently changing an existing request's hours
        if (funding.Deduction.TotalHours != request.RequestedHours)
        {
            throw new ValidationException(
                "The requested holiday hours have changed. The employee must submit a new request.");
        }

        // 8. Explicit debt authorization
        if (funding.RequiresDebt && !dto.AuthorizeDebt)
        {
            throw new ValidationException(
                "Explicit authorization is required for statutory holiday debt");
        }

        if (!funding.RequiresDebt && dto.AuthorizeDebt)
        {
            throw new ValidationException(
                "This request does not require statutory holiday debt authorization");
        }

        // 9. Verify that every requested hour was allocated
        decimal allocatedHours = calculation.NewAllocations
            .Sum(a => a.Hours);

        if (allocatedHours != request.RequestedHours)
        {
            throw new ValidationException("Holiday account allocation does not match requested hours");
        }

        // 10. Group allocations by holiday date and earning period
        var deductions = calculation.NewAllocations
            .GroupBy(a => new
            {
                a.Date,
                a.EarningPeriodStart
            })
            .Select(g => new
            {
                g.Key.Date,
                g.Key.EarningPeriodStart,
                Hours = g.Sum(a => a.Hours)
            })
            .ToList();

        // 11. Create negative ledger entries
        foreach (var deduction in deductions)
        {
            string accountId = GetOrCreateAllocationAccount(
                request.UserId,
                request.AccountType,
                deduction.EarningPeriodStart,
                deduction.Date);

            db.Insert(new HolidayAccountEntry
            {
                HolidayAccountEntryId = Guid.NewGuid().ToString(),
                HolidayAccountId = accountId,
                EffectiveDate = deduction.Date,
                EntryType = HolidayAccountEntry.Deduction,
                Hours = -deduction.Hours,
                ReferenceId = request.HolidayRequestId,
                CreatedAtUtc = DateTime.UtcNow
            });
        }

        // 12. Record Accountant approval
        request.Status = HolidayRequest.Approved;

        request.DebtAuthorized = funding.RequiresDebt && dto.AuthorizeDebt;

        request.ReviewedByUserId = accountantId;
        request.ReviewedAtUtc = DateTime.UtcNow;
        request.ReviewComment = dto.ReviewComment?.Trim();

        db.Update(request);

        // 13. Save everything together
        transaction.Commit();

        return new HolidayRequestDto(request);
    }
}