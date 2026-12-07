using Facet;
using Infra;

namespace Service.RequestDtos;

[Facet(sourceType: typeof(HolidayTransferRequest),
    exclude:
    [
        nameof(HolidayTransferRequest.HolidayTransferRequestId),
        nameof(HolidayTransferRequest.UserId),
        nameof(HolidayTransferRequest.SourceHolidayAccountId),
        nameof(HolidayTransferRequest.AccountType),
        nameof(HolidayTransferRequest.DestinationHolidayAccountId),
        nameof(HolidayTransferRequest.RequestedHours),
        nameof(HolidayTransferRequest.Reason),
        nameof(HolidayTransferRequest.Status),
        nameof(HolidayTransferRequest.CreatedAtUtc),
        nameof(HolidayTransferRequest.WrittenAgreementReference),
        nameof(HolidayTransferRequest.ReviewedByUserId),
        nameof(HolidayTransferRequest.ReviewedAtUtc),
        nameof(HolidayTransferRequest.Employee)
    ])]
public partial class RejectHolidayTransferRequestDto;