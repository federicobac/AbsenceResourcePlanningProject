using System.ComponentModel.DataAnnotations;
using Infra;
using LinqToDB;
using Service.RequestDtos;
using Service.Security;

namespace Service;

public class EmployeeAbsenceService(
    MyDatabaseConnection db,
    WorkingScheduleService workingScheduleService,
    HolidayAccrualService holidayAccrualService)
{
    public EmployeeAbsenceDto RecordAbsence(
        string userId,
        string accountantId,
        CreateEmployeeAbsenceRequestDto dto)
    {
        // Validate Accountant
        if (!db.Users.Any(u =>
                u.UserId == accountantId &&
                u.Role == UserRoles.Accountant))
        {
            throw new ValidationException("Accountant not found");
        }
        
        // Validate employee
        if (!db.Users.Any(u =>
                u.UserId == userId &&
                u.Role == UserRoles.Employee))
        {
            throw new ValidationException("Employee not found");
        }
        
        // Validate dates
        if (dto.StartDate == default ||
            dto.EndDate == default ||
            dto.EndDate < dto.StartDate)
        {
            throw new ValidationException("Invalid absence date range");
        }
        
        // Validate absence type
        if (dto.AbsenceType is not (
            EmployeeAbsence.SickPaid or
            EmployeeAbsence.UnpaidLeave or
            EmployeeAbsence.NoShow))
        {
            throw new ValidationException("Invalid absence type");
        }
        
        // Validate partial-day absences
        if (dto.AbsentHours.HasValue)
        {
            if (dto.StartDate != dto.EndDate)
                throw new ValidationException("Partial-hour absences must cover one date");

            decimal scheduledHours = workingScheduleService.GetScheduledHoursForDate(
                userId,
                dto.StartDate);

            if (dto.AbsentHours.Value <= 0m ||
                dto.AbsentHours.Value > scheduledHours)
            {
                throw new ValidationException(
                    "Absent hours must be greater than zero " +
                    "and cannot exceed scheduled hours");
            }
        }
        
        // Prevent overlapping absence records
        bool overlaps = db.EmployeeAbsences.Any(a =>
            a.UserId == userId &&
            a.StartDate <= dto.EndDate &&
            a.EndDate >= dto.StartDate);

        if (overlaps)
            throw new ValidationException("An absence already exists for these dates");
        
        // Determine accrual eligibility
        bool accrualEligible = dto.AbsenceType == EmployeeAbsence.SickPaid;

        var absence = new EmployeeAbsence
        {
            EmployeeAbsenceId = Guid.NewGuid().ToString(),
            UserId = userId,
            AbsenceType = dto.AbsenceType,
            
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            
            AbsentHours = dto.AbsentHours,
            
            AccrualEligible = accrualEligible,
            Comment = dto.Comment?.Trim(),
            RecordedByUserId = accountantId,
            CreatedAtUtc = DateTime.UtcNow
        };

        using var transaction = db.BeginTransaction();

        db.Insert(absence);
        
        holidayAccrualService.AdjustPostedAccrualForAbsence(absence);

        transaction.Commit();
        
        return new EmployeeAbsenceDto(absence);
    }

    public List<EmployeeAbsenceDto> GetEmployeeAbsences(string userId)
    {
        if (!db.Users.Any(u =>
                u.UserId == userId))
        {
            throw new ValidationException("Employee not found");
        }

        return db.EmployeeAbsences
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.StartDate)
            .ToList()
            .Select(a => new EmployeeAbsenceDto(a))
            .ToList();
    }
}