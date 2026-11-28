using System.ComponentModel.DataAnnotations;
using Infra;
using LinqToDB;
using Service.RequestDtos;
using Service.Security;

namespace Service;

public class HolidayRequestService(
    MyDatabaseConnection db,
    HolidayDeductionService deductionService,
    HolidayBalanceProjectionService projectionService,
    GlobalRuleSetService globalRuleSetService,
    WorkingScheduleService  workingScheduleService,
    HolidayDateService holidayDateService,
    HolidayAccountService holidayAccountService)
{
    private static DateOnly Today()
    {
        var timezone = TimeZoneInfo.FindSystemTimeZoneById(
            "Europe/Copenhagen");

        var danishTime = TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.UtcNow, timezone);
        
        return DateOnly.FromDateTime(danishTime);
    }

    private static void ValidateAccountType(string accountType)
    {
        if (accountType is not (
            HolidayAccount.Statutory or HolidayAccount.SixthWeek))
        {
            throw new ValidationException("Invalid holiday account type");
        }
    }
    private static void ValidateDates(DateOnly startDate, DateOnly endDate)
    {
        if (startDate == default || endDate == default)
            throw new ValidationException("Start and end dates are required");
        
        if (endDate < startDate)
            throw new ValidationException("End date cannot be before start date");

        if (startDate < Today())
            throw new ValidationException("Holiday requests cannot start in the past");
    }

    private void ValidateNoOverlap(
        string userId,
        DateOnly startDate,
        DateOnly endDate,
        string? excludeRequestId = null)
    {
        bool overlaps = db.HolidayRequests.Any(r =>
            r.UserId == userId &&
            
            r.HolidayRequestId != excludeRequestId &&

            (r.Status == HolidayRequest.Pending ||
             r.Status == HolidayRequest.Approved) &&

            r.StartDate <= endDate &&
            r.EndDate >= startDate);

        if (overlaps)
            throw new ValidationException(
                "An existing holiday request overlaps these dates");
    }

    public HolidayDeductionPreviewDto PreviewRequest(string userId,
        CreateHolidayRequestRequestDto dto,
        string? excludeRequestId = null)
    {
        if (!db.Users.Any(u =>
                u.UserId == userId &&
                u.Role == UserRoles.Employee))
        {
            throw new ValidationException("Employee not found");
        }
        ValidateAccountType(dto.AccountType);
        
        ValidateDates(dto.StartDate, dto.EndDate);
        
        ValidateNoOverlap(
            userId,
            dto.StartDate,
            dto.EndDate,
            excludeRequestId);

        return deductionService.PreviewDeduction(
            userId,
            dto.StartDate,
            dto.EndDate);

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

        for (int i = 0; i < 365 && countedDays < maxDays; ++i)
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
            throw new ValidationException("Cannot determine the permitted holiday debt from the working schedule");
        
        return totalHours;
        
    }

    private record PlannedHolidayDay(
        DateOnly Date,
        decimal Hours,
        bool IsNewRequest);

    private record SimulatedDeduction(
        DateOnly Date,
        DateOnly EarningPeriodStart,
        decimal Hours,
        bool IsNewRequest);
    
    private record FundingCalculation(
        HolidayFundingPreviewDto Preview,
        List<SimulatedDeduction> NewAllocations);

    private FundingCalculation EvaluateFunding(string userId,
        CreateHolidayRequestRequestDto dto,
        string? excludeRequestId = null)
    {
        var deduction = PreviewRequest(userId,
            dto,
            excludeRequestId);

        var plannedDays = deduction.Days
            .Select(d => new PlannedHolidayDay(
                d.Date,
                d.Hours,
                true))
            .ToList();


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
                    .FirstOrDefault(a=>
                        a.EarningPeriodStart <=  day.Date && 
                        a.EarningPeriodEnd >= day.Date);

                if (earningAccount is null)
                    throw new ValidationException($"No Statutory earning found for {day.Date}");

                if (earningAccount.UsagePeriodEnd > horizon)
                    horizon = earningAccount.UsagePeriodEnd;
            }
        }
        var approvedRequests = db.HolidayRequests
            .Where(r =>
                r.UserId == userId && 
                r.AccountType == dto.AccountType &&
                r.Status == HolidayRequest.Approved &&
                r.StartDate <= horizon)
            .ToList();

        foreach (var request in approvedRequests)
        {
            bool posted = db.HolidayAccountEntries.Any(e =>
                e.ReferenceId == request.HolidayRequestId &&
                e.EntryType == "DEDUCTION");
            
            if (posted)
                continue;
            
            var approvedDeduction = deductionService.PreviewDeduction(
                userId,
                request.StartDate,
                request.EndDate);
            
            plannedDays.AddRange(
                approvedDeduction.Days
                    .Where(d=> d.Date <= horizon)
                    .Select(d => new PlannedHolidayDay(
                        d.Date,
                        d.Hours,
                        false)));
        }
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
                
                // Check future approved deductions already stored in the ledger.
        var postedDates =
            (from entry in db.HolidayAccountEntries
             join account in db.HolidayAccounts
                 on entry.HolidayAccountId equals account.HolidayAccountId
             where account.UserId == userId
                   && account.AccountType == dto.AccountType
                   && entry.EntryType == "DEDUCTION"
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

                // Sixth-week accounts cannot have a negative balance.
                if (dto.AccountType == HolidayAccount.SixthWeek)
                    throw new ValidationException(
                        $"Insufficient sixth-week holiday hours on {date}");

                // Statutory debt must belong to the earning period
                // active when the debt occurs.
                if (date < account.EarningPeriodStart ||
                    date > account.EarningPeriodEnd)
                {
                    throw new ValidationException(
                        $"Statutory holiday account cannot remain negative on {date}");
                }

                decimal debt = -balance;

                decimal limit = GetDebtLimitHours(userId, date);

                if (debt > limit)
                    throw new ValidationException(
                        $"Statutory holiday debt exceeds the permitted limit on {date}");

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
        
        

        foreach (var day in plannedDays.OrderBy(d => d.Date))
        {
            var projection = projectionService.GetProjectedBalance(
                userId,
                dto.AccountType,
                day.Date);

            decimal remaining = day.Hours;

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

            if (dto.AccountType == HolidayAccount.SixthWeek)
                throw new ValidationException($"Insuficient sixth-week holiday hours on{day.Date}");

            var currentAccount = projection.Accounts
                .FirstOrDefault(a =>
                    a.EarningPeriodStart <= day.Date &&
                    a.EarningPeriodEnd >= day.Date);
            
            if (currentAccount is null)
                throw new ValidationException($"No statutory earning account found for {day.Date}");
            
            allocations.Add( new SimulatedDeduction(
                day.Date,
                currentAccount.EarningPeriodStart,
                remaining,
                day.IsNewRequest));
            
            decimal balanceAfterDebt = currentAccount.BalanceHours -
                                       Spent(currentAccount.EarningPeriodStart, day.Date);
            
            decimal currentDebt = Math.Max(0m, -balanceAfterDebt);

            decimal permittedDebt = GetDebtLimitHours(
                userId,
                day.Date);
            
            if (currentDebt > permittedDebt)
                throw new ValidationException($"Statutory holiday exceeds the permitted limit on {day.Date}");

            requiresDebt = true;
            
            if( currentDebt > peakDebtHours)
            {
                peakDebtHours = currentDebt;
                debtLimitHours = permittedDebt;
            }

            recoveryPeriods[currentAccount.EarningPeriodStart] =
                currentAccount.EarningPeriodEnd;
        }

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
                throw new ValidationException($"$Statutory holiday debt must be repaid by {recoveryDate}]");
            
            recoveries.Add(new HolidayDebtRecoveryDto(
                recoveryDate,
                recoveryBalance));
        }

        var finalProjection = projectionService.GetProjectedBalance(
            userId,
            dto.AccountType,
            dto.EndDate);

        decimal finalBalance = finalProjection.Accounts.Sum(a =>
            a.BalanceHours -
            Spent(a.EarningPeriodStart, dto.EndDate));
        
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
                .Where(a=>a.IsNewRequest)
                .ToList());

    }
    
    public HolidayFundingPreviewDto PreviewFunding(string userId, CreateHolidayRequestRequestDto dto)
    {
        return EvaluateFunding(userId, dto).Preview;
    }

    public HolidayRequestDto CreateRequest(string userId, CreateHolidayRequestRequestDto dto)
    {
        using var transaction = db.BeginTransaction();

        var funding = PreviewFunding(userId, dto);

        var request = new HolidayRequest()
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
        if (!db.Users.Any(u =>
                u.UserId == userId &&
                u.Role == UserRoles.Employee))
        {
            throw new ValidationException("Employee not found");
        }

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
            .Where(r=> r.Status == HolidayRequest.Pending)
            .OrderBy(r=> r.CreatedAtUtc)
            .ToList()
            .Select(r => new HolidayRequestDto(r))
            .ToList();
    }

    public HolidayRequestDto RejectRequest(
        string requestId,
        string accountantId,
        RejectHolidayRequestRequestDto dto)
    {
        using var transaction = db.BeginTransaction();

        if (!db.Users.Any(u =>
                u.UserId == accountantId &&
                u.Role == UserRoles.Accountant))
        {
            throw new ValidationException("Account not found");
        }

        var request = db.HolidayRequests
            .FirstOrDefault(r =>
                r.HolidayRequestId == requestId);
        
        if (request is null)
            throw new ValidationException("Holiday not found");
        
        if(request.Status != HolidayRequest.Pending)
            throw new ValidationException("Only pending holiday requests can be rejected");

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
         .GetProjectionAccounts(userId,holidayDate)
         .FirstOrDefault(a => 
             a.AccountType == accountType &&
             a.EarningPeriodStart == earningPeriodStart && 
             a.UsagePeriodStart <= holidayDate &&
             a.UsagePeriodEnd >= holidayDate);

     if (account is null)
         throw new ValidationException($"No elegible holiday account found for {holidayDate}");
     
     if (!string.IsNullOrEmpty(account.HolidayAccountId))
         return account.HolidayAccountId;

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

    public HolidayRequestDto ApproveRequest(
        string requestId,
        string accountantId,
        ApproveHolidayRequestRequestDto dto)
    {
        using var transaction = db.BeginTransaction();

        if (!db.Users.Any(u =>
                u.UserId == accountantId &&
                u.Role == UserRoles.Accountant))
        {
            throw new ValidationException("Account not found");
        }

        var request = db.HolidayRequests
            .FirstOrDefault(r =>
                r.HolidayRequestId == requestId);
        if (request is null)
            throw new ValidationException("Holiday request not found");
        
        if (request.Status != HolidayRequest.Pending)
            throw new ValidationException("Only pending holiday request can be approved");

        if (db.HolidayAccountEntries.Any(e =>
                e.ReferenceId == request.HolidayRequestId &&
                e.EntryType == "DEDUCTION"))
        {
            throw new ValidationException("Holiday deductions have already been recorded");
        }

        var requestDto = new CreateHolidayRequestRequestDto
        {
            AccountType = request.AccountType,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            Comment = request.Comment
        };

        var calculation = EvaluateFunding(
            request.UserId,
            requestDto,
            request.HolidayRequestId);

        var funding = calculation.Preview;

        if (funding.Deduction.TotalHours != request.RequestedHours)
        {
            throw new ValidationException("The requested holiday hours have changed." +
                                          "The employee must submit a new request.");
        }

        if (funding.RequiresDebt && !dto.AuthorizeDebt)
        {
            throw new ValidationException("Explicit authorization is required for statutory holiday debt");
        }

        if (!funding.RequiresDebt && dto.AuthorizeDebt)
        {
            throw new ValidationException("This request does not require statutory holiday debt authorization");
        }

        decimal allocatedHours = calculation.NewAllocations
            .Sum(a => a.Hours);

        if (allocatedHours != request.RequestedHours)
        {
            throw new ValidationException("Holiday account allocations does not match requested hours");
        }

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

                EntryType = "DEDUCTION",

                Hours = -deduction.Hours,

                ReferenceId = request.HolidayRequestId,

                CreatedAtUtc = DateTime.UtcNow

            });
        }

        request.Status = HolidayRequest.Approved;

        request.DebtAuthorized = funding.RequiresDebt && dto.AuthorizeDebt;

        request.ReviewedByUserId = accountantId;
        request.ReviewedAtUtc = DateTime.UtcNow;
        request.ReviewComment = dto.ReviewComment?.Trim();

        db.Update(request);
        
        transaction.Commit();

        return new HolidayRequestDto(request);
    }
    
}