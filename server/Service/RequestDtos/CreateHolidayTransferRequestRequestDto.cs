using Facet;
using Infra;

namespace Service.RequestDtos;

[Facet(
    sourceType: typeof(HolidayTransferRequest),
    exclude:
    [
        nameof(HolidayTransferRequest.HolidayTransferRequestId),
        nameof(HolidayTransferRequest.UserId),
        nameof(HolidayTransferRequest.AccountType),
        nameof(HolidayTransferRequest.DestinationHolidayAccountId),
        nameof(HolidayTransferRequest.Status),
        nameof(HolidayTransferRequest.CreatedAtUtc),
        nameof(HolidayTransferRequest.WrittenAgreementReference),
        nameof(HolidayTransferRequest.ReviewedByUserId),
        nameof(HolidayTransferRequest.ReviewedAtUtc),
        nameof(HolidayTransferRequest.ReviewComment),
        nameof(HolidayTransferRequest.Employee)
    ])]
public partial class CreateHolidayTransferRequestRequestDto;