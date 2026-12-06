using Facet;
using Infra;

namespace Service.RequestDtos;

[Facet(sourceType: typeof(HolidayCancellationRequest),
    exclude:
    [
        nameof(HolidayCancellationRequest.HolidayCancellationRequestId),
        nameof(HolidayCancellationRequest.HolidayRequestId),
        nameof(HolidayCancellationRequest.UserId),
        nameof(HolidayCancellationRequest.Reason),
        nameof(HolidayCancellationRequest.Status),
        nameof(HolidayCancellationRequest.CreatedAtUtc),
        nameof(HolidayCancellationRequest.ReviewedByUserId),
        nameof(HolidayCancellationRequest.ReviewedAtUtc),
        nameof(HolidayCancellationRequest.Employee),
        nameof(HolidayCancellationRequest.Holiday)
    ])]
public partial class ReviewHolidayCancellationRequestDto;