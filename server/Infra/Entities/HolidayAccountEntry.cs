using LinqToDB.Mapping;

namespace Infra;

public class HolidayAccountEntry
{
    //Ledger entry types
    public const string Accrual = "ACCRUAL";
    public const string AccrualAdjustment = "ACCRUAL_ADJUSTMENT";
    public const string Deduction = "DEDUCTION";
    public const string Reversal = "REVERSAL";
    public const string TransferOut = "TRANSFER_OUT";
    public const string TransferIn = "TRANSFER_IN";
    
    [PrimaryKey] public string HolidayAccountEntryId { get; set; }
    public string HolidayAccountId { get; set; }
    public DateOnly EffectiveDate { get; set; }
    public string EntryType { get; set; }
    public decimal Hours { get; set; }
    public string? ReferenceId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}