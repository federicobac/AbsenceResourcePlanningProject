using System.ComponentModel.DataAnnotations;
using Infra;
using LinqToDB;
using Service.RequestDtos;
using Service.Security;

namespace Service;

public class HolidayCancellationService(MyDatabaseConnection db)
{
    private static DateOnly Today()
    {
        var timezone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Copenhagen");

        var danishTime = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, timezone);

        return DateOnly.FromDateTime(danishTime);
    }

    public HolidayCancellationRequestDto CreateCancellationRequest(
        string userId,
        string holidayRequestId,
        CreateHolidayCancellationRequestRequestDto dto)
    {
        using var transaction = db.BeginTransaction();

        // 1. Retrieve the employee's original holiday
        var holiday = db.HolidayRequests
            .FirstOrDefault(r =>
                r.HolidayRequestId == holidayRequestId &&
                r.UserId == userId);

        if (holiday is null)
            throw new ValidationException("Holiday request not found");

        // 2. Only approved holidays can be cancelled
        if (holiday.Status != HolidayRequest.Approved)
            throw new ValidationException("Only approved holidays can be cancelled");

        // 3. The holiday must not have started
        if (holiday.StartDate <= Today())
            throw new ValidationException("Cancellation must be requested before the holiday begins");

        // 4. Prevent duplicate cancellation requests
        bool alreadyPending = db.HolidayCancellationRequests
            .Any(c =>
                c.HolidayRequestId == holidayRequestId &&
                c.Status == HolidayCancellationRequest.Pending);

        if (alreadyPending)
            throw new ValidationException("A cancellation request is already pending");

        // 5. Verify that approval recorded its deductions
        bool hasDeductions = db.HolidayAccountEntries
            .Any(e =>
                e.ReferenceId == holidayRequestId &&
                e.EntryType == "DEDUCTION");

        if (!hasDeductions)
            throw new ValidationException("The approved holiday has no recorded deductions");

        // 6. Create the cancellation request
        var cancellation = new HolidayCancellationRequest
        {
            HolidayCancellationRequestId = Guid.NewGuid().ToString(),
            HolidayRequestId = holidayRequestId,
            UserId = userId,
            Reason = dto.Reason?.Trim(),
            Status = HolidayCancellationRequest.Pending,
            CreatedAtUtc = DateTime.UtcNow,

            ReviewedByUserId = null,
            ReviewedAtUtc = null,
            ReviewComment = null
        };

        db.Insert(cancellation);
        transaction.Commit();

        return new HolidayCancellationRequestDto(cancellation);
    }
    
    public List<HolidayCancellationRequestDto> GetMyCancellations(string userId)
    {
        return db.HolidayCancellationRequests
            .Where(c => c.UserId == userId)
            .OrderByDescending(c => c.CreatedAtUtc)
            .ToList()
            .Select(c => new HolidayCancellationRequestDto(c))
            .ToList();
    }

    public List<HolidayCancellationRequestDto> GetPendingCancellations()
    {
        return db.HolidayCancellationRequests
            .Where(c => c.Status == HolidayCancellationRequest.Pending)
            .OrderBy(c => c.CreatedAtUtc)
            .ToList()
            .Select(c => new HolidayCancellationRequestDto(c))
            .ToList();
    }

    private void ValidateAccountant(string accountantId)
    {
        if (!db.Users.Any(u =>
                u.UserId == accountantId &&
                u.Role == UserRoles.Accountant))
        {
            throw new ValidationException("Account account not found");
        }
    }

    public HolidayCancellationRequestDto RejectCancellation(
        string cancellationId,
        string accountantId,
        ReviewHolidayCancellationRequestDto dto)
    {
        using var transaction = db.BeginTransaction();
        
        ValidateAccountant(accountantId);
        
        var cancellation = db.HolidayCancellationRequests
            .FirstOrDefault(c => c.HolidayCancellationRequestId == cancellationId);

        if (cancellation is null)
            throw new ValidationException("Cancellation request not found");

        if (cancellation.Status != HolidayCancellationRequest.Pending)
            throw new ValidationException("Only pending cancellation requests can be rejected");

        cancellation.Status = HolidayCancellationRequest.Rejected;

        cancellation.ReviewedByUserId = accountantId;
        cancellation.ReviewedAtUtc = DateTime.UtcNow;
        cancellation.ReviewComment = dto.ReviewComment?.Trim();

        db.Update(cancellation);
        
        transaction.Commit();
        
        return new HolidayCancellationRequestDto(cancellation);
    }

    public HolidayCancellationRequestDto ApproveCancellation(
        string cancellationId,
        string accountantId,
        ReviewHolidayCancellationRequestDto dto)
    {
        using var transaction = db.BeginTransaction();
        
        // 1. Validate Accountant
        ValidateAccountant(accountantId);
        
        // 2. Retrieve cancellation request
        var cancellation = db.HolidayCancellationRequests
            .FirstOrDefault(c => c.HolidayCancellationRequestId == cancellationId);

        if (cancellation is null)
            throw new ValidationException("Cancellation request not found");
        
        // 3. Only pending cancellations can be approved
        if (cancellation.Status != HolidayCancellationRequest.Pending)
            throw new ValidationException("Only pending cancellation requests can be approved");
        
        // 4. Retrieve original holiday
        var holiday = db.HolidayRequests
            .FirstOrDefault(r =>
                r.HolidayRequestId == cancellation.HolidayRequestId &&
                r.UserId == cancellation.UserId);

        if (holiday is null)
            throw new ValidationException("Original holiday request not found");
        
        // 5. Original holiday must still be Approved
        if (holiday.Status != HolidayRequest.Approved)
            throw new ValidationException("Only approved holidays can be cancelled");
        
        // 6. Cancellation must be approved before holiday begins
        if (holiday.StartDate <= Today())
            throw new ValidationException("Cancellation cannot be approved after the holiday begins");
        
        // 7. Prevent duplicate approved cancellations
        bool alreadyCancelled = db.HolidayCancellationRequests
            .Any(c =>
                c.HolidayRequestId == holiday.HolidayRequestId &&
                c.Status == HolidayCancellationRequest.Approved);

        if (alreadyCancelled)
            throw new ValidationException("Holiday cancellation has already been approved");
        
        // 8. Retrieve original deduction entries
        var deductions = db.HolidayAccountEntries
            .Where(e =>
                e.ReferenceId == holiday.HolidayRequestId &&
                e.EntryType == "DEDUCTION")
            .ToList();

        if (deductions.Count == 0)
            throw new ValidationException("No holiday deductions found to reverse");
        
        // 9. Verify original deductions are complete and valid
        if (deductions.Any(e => e.Hours >= 0m) ||
            deductions.Sum(e => e.Hours) != -holiday.RequestedHours)
        {
            throw new ValidationException("Original holiday deductions are inconsistent");
        }
        
        // 10. Create matching positive reversal entries
        foreach (var deduction in deductions)
        {
            var reversal = new HolidayAccountEntry
            {
                HolidayAccountEntryId = Guid.NewGuid().ToString(),
                HolidayAccountId = deduction.HolidayAccountId,
                EffectiveDate = deduction.EffectiveDate,
                EntryType = "REVERSAL",
                Hours = -deduction.Hours,
                ReferenceId = cancellation.HolidayCancellationRequestId,
                CreatedAtUtc = DateTime.UtcNow
            };
            
            db.Insert(reversal);
        }
        
        // 11. Update original holiday
        holiday.Status = HolidayRequest.Cancelled;

        db.Update(holiday);
        
        // 12. Record Accountant's decision
        cancellation.Status = HolidayCancellationRequest.Approved;

        cancellation.ReviewedByUserId = accountantId;
        cancellation.ReviewedAtUtc = DateTime.UtcNow;
        cancellation.ReviewComment = dto.ReviewComment?.Trim();

        db.Update(cancellation);
        
        // 13. Commit all changes
        transaction.Commit();
        
        return new HolidayCancellationRequestDto(cancellation);
    }
}