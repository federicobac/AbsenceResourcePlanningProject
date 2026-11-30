using LinqToDB.Mapping;

namespace Infra;

public class HolidayCancellationRequests
{
    public const string Pending = "Pending";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";

    [PrimaryKey] public string HolidayCancellationRequestId { get; set; }

    public string HolidayRequestId { get; set; }

    public string UserId { get; set; }

    public string? Reason { get; set; }

    public string Status { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    
    public string? ReviewedByUserId { get; set; }

    public DateTime? ReviewedAtUtc { get; set; }

    public string? ReviewComment { get; set; }
}