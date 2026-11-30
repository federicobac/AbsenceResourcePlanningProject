using System.ComponentModel.DataAnnotations;
using Infra;
using LinqToDB;
using Service.RequestDtos;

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
}