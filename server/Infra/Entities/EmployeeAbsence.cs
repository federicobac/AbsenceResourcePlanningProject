using LinqToDB.Mapping;

namespace Infra;

public class EmployeeAbsence
{
    public const string SickPaid = "SICK_PAID";
    public const string UnpaidLeave = "UNPAID_LEAVE";
    public const string NoShow = "NO_SHOW";

    [PrimaryKey] public string EmployeeAbsenceId { get; set; }
    public string UserId { get; set; }
    public string AbsenceType { get; set; }

    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }

    // Null represents a full-day absence. A value represents hours absent on a single date.
    public decimal? AbsentHours { get; set; }
    
    public bool AccrualEligible { get; set; }
    public string? Comment { get; set; }
    public string RecordedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}