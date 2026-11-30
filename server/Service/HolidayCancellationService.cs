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
        var timezone = TimeZoneInfo.FindSystemTimeZoneById(
            "Europe/Copenhagen");

        var danishTime = TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.UtcNow,
            timezone);

        return DateOnly.FromDateTime(danishTime);
    }

    public HolidayCancellationRequestDto CreateCancellationRequest(
        string userId,
        string holidayRequestId,
        CreateHolidayCancellationRequestRequestDto dto)
    {
        using var transaction = db.BeginTransaction();

        var holiday = db.HolidayRequests
            .FirstOrDefault(r =>
                r.HolidayRequestId == holidayRequestId &&
                r.UserId == userId);
        
        if (holiday is null)
            throw new ValidationException("Holiday request not found");

        if (holiday.Status != HolidayRequest.Approved)
            throw new ValidationException("Only approved holidays can be cancelled");
        
        if(holiday.StartDate <= Today())
            throw new ValidationException("Cancellation must be requested before the holiday begins");

        bool alreadyPending = db.HolidayCancellationRequest
            .Any(c =>
                c.HolidayRequestId == holidayRequestId &&
                c.Status == HolidayCancellationRequests.Pending);
        
        if (alreadyPending)
            throw new ValidationException("A cancellation request is already pending");

        bool hasDeduction = db.HolidayAccountEntries
            .Any(e =>
                e.ReferenceId == holidayRequestId &&
                e.EntryType == "DEDUCTION");

        if (!hasDeduction)
            throw new ValidationException("The approved holiday has no recorded deductions");

        var cancellation = new HolidayCancellationRequests
        {
            HolidayCancellationRequestId = Guid.NewGuid().ToString(),
            HolidayRequestId = holidayRequestId,
            UserId = userId,
            Reason = dto.Reason?.Trim(),
            Status = HolidayCancellationRequests.Pending,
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
        return db.HolidayCancellationRequest
            .Where(c => c.UserId == userId)
            .OrderByDescending(c => c.CreatedAtUtc)
            .ToList()
            .Select(c => new HolidayCancellationRequestDto(c))
            .ToList();
    }

    public List<HolidayCancellationRequestDto> GetPendingCancellations()
    {
        return db.HolidayCancellationRequest
            .Where(c =>
                c.Status == HolidayCancellationRequests.Pending)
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

        var cancellation = db.HolidayCancellationRequest
            .FirstOrDefault(c =>
                c.HolidayCancellationRequestId == cancellationId);

        if (cancellation is null)
            throw new ValidationException("Cancellation request not found");

        if (cancellation.Status != HolidayCancellationRequests.Pending)
            throw new ValidationException("Only pending cancellation request can be rejected");

        cancellation.Status = HolidayCancellationRequests.Rejected;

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
        
        ValidateAccountant(accountantId);

        var cancellation = db.HolidayCancellationRequest
            .FirstOrDefault(c =>
                c.HolidayCancellationRequestId == cancellationId);

        if (cancellation is null)
            throw new ValidationException("Cancellation request not found");

        if (cancellation.Status != HolidayCancellationRequests.Pending)
            throw new ValidationException("Only pending cancellation request can be approved");

        var holiday = db.HolidayRequests
            .FirstOrDefault(r =>
                r.HolidayRequestId == cancellation.HolidayRequestId &&
                r.UserId == cancellation.UserId);

        if (holiday is null)
            throw new ValidationException("Original holiday request not found");

        if (holiday.Status != HolidayRequest.Approved)
            throw new ValidationException("Only approved holidays can be canceled");

        if (holiday.StartDate <= Today())
            throw new ValidationException("Cancellation cannot be approved after the holiday begins");

        bool alreadyCancelled = db.HolidayCancellationRequest
            .Any(c =>
                c.HolidayRequestId == holiday.HolidayRequestId &&
                c.Status == HolidayCancellationRequests.Approved);

        if (alreadyCancelled)
            throw new ValidationException("Holiday cancellation has already been approved");

        var deductions = db.HolidayAccountEntries
            .Where(e =>
                e.ReferenceId == holiday.HolidayRequestId &&
                e.EntryType == "DEDUCTION")
            .ToList();

        if (deductions.Count == 0)
            throw new ValidationException("No holiday deductions found to reverse");

        if (deductions.Any(e => e.Hours >= 0m) ||
            deductions.Sum(e => e.Hours) != -holiday.RequestedHours)
        {
            throw new ValidationException("Original holiday deductions are inconsistent");
        }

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

        holiday.Status = HolidayRequest.Cancelled;

        db.Update(holiday);

        cancellation.Status = HolidayCancellationRequests.Approved;

        cancellation.ReviewedByUserId = accountantId;
        cancellation.ReviewedAtUtc = DateTime.UtcNow;
        cancellation.ReviewComment = dto.ReviewComment?.Trim();

        db.Update(cancellation);
        transaction.Commit();
        ;
        return new HolidayCancellationRequestDto(cancellation);
    }
}