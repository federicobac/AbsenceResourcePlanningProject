using LinqToDB.Mapping;

namespace Infra;

public class HolidayTransferRequest
{
    public const string Pending = "Pending";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";

    [PrimaryKey] public string HolidayTransferRequestId { get; set; }
    public string UserId { get; set; }

    // Source account
    public string SourceHolidayAccountId { get; set; }
    public string AccountType { get; set; }

    // Destination is assigned during approval
    public string? DestinationHolidayAccountId { get; set; }

    // Requested transfer
    public decimal RequestedHours { get; set; }
    public string? Reason { get; set; }
    public string Status { get; set; }
    public DateTime CreatedAtUtc { get; set; }

    // Written agreement
    public string? WrittenAgreementReference { get; set; }

    // Accountant review
    public string? ReviewedByUserId { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
    public string? ReviewComment { get; set; }
    
    [Association(
        ThisKey = nameof(UserId),
        OtherKey = nameof(User.UserId))]
    public User Employee {get; set;}
}