using System.ComponentModel.DataAnnotations;
using Infra;
using LinqToDB;
using Service.RequestDtos;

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
                c.Status == HolidayCancellationRequest.Pending);
        
        if (alreadyPending)
            throw new ValidationException("A cancellation request is already pending");

        bool hasDeduction = db.HolidayAccountEntries
            .Any(e =>
                e.ReferenceId == holidayRequestId &&
                e.EntryType == "DEDUCTION");

        if (!hasDeduction)
            throw new ValidationException("The approved holiday has no recorded deductions");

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
                c.Status == HolidayCancellationRequest.Pending)
            .OrderBy(c => c.CreatedAtUtc)
            .ToList()
            .Select(c => new HolidayCancellationRequestDto(c))
            .ToList();
    }
}