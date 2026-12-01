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
        if (!db.Users.Any(u =>
                u.UserId == accountantId &&
                u.Role == UserRoles.Accountant))
        {
            throw new ValidationException("Account not found");
        }

        if (!db.Users.Any(u =>
                u.UserId == userId &&
                u.Role == UserRoles.Employee))
        {
            throw new ValidationException("Employee not found");
        }

        if (dto.StartDate == default ||
            dto.EndDate == default ||
            dto.EndDate < dto.StartDate)
        {
            throw new ValidationException("Invalid absence range");
        }

        if (dto.AbsenceType is not (
            EmployeeAbsence.SickPaid or
            EmployeeAbsence.UnpaidLeave or
            EmployeeAbsence.NoShow))
        {
            throw new ValidationException("Invalid absence type");
        }

        if (dto.AbsentHours.HasValue)
        {
            if (dto.StartDate != dto.EndDate)
                throw new ValidationException("Partial-hour absences must cover one date");

            decimal scheduleHours =
                workingScheduleService.GetScheduledHoursForDate(
                    userId,
                    dto.StartDate);

            if (dto.AbsentHours.Value <= 0m ||
                dto.AbsentHours.Value > scheduleHours)
            {
                throw new ValidationException("Absent hours must be greater than zero " +
                                              "and cannot exceed scheduled hours");
            }
        }

        bool overlaps = db.EmployeeAbsences.Any(a =>
            a.UserId == userId &&
            a.StartDate <= dto.EndDate &&
            a.EndDate >= dto.StartDate);

        if (overlaps)
            throw new ValidationException("An absence already exists for these dates");

        bool accrualElegible = dto.AbsenceType == EmployeeAbsence.SickPaid;

        var absence = new EmployeeAbsence
        {
            EmployeeAbsenceId = Guid.NewGuid().ToString(),
            UserId = userId,
            AbsenceType = dto.AbsenceType,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            AbsentHours = dto.AbsentHours,
            AccrualEligible = accrualElegible,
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