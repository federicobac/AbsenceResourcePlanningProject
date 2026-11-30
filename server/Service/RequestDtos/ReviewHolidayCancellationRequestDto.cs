using Facet;
using Infra;

namespace Service.RequestDtos;

[Facet(
    sourceType: typeof(HolidayCancellationRequests),
    exclude:
    [
        nameof(HolidayCancellationRequests.HolidayCancellationRequestId),
        nameof(HolidayCancellationRequests.HolidayRequestId),
        nameof(HolidayCancellationRequests.UserId),
        nameof(HolidayCancellationRequests.Reason),
        nameof(HolidayCancellationRequests.Status),
        nameof(HolidayCancellationRequests.CreatedAtUtc),
        nameof(HolidayCancellationRequests.ReviewedByUserId),
        nameof(HolidayCancellationRequests.ReviewedAtUtc)
    ])]
public partial class ReviewHolidayCancellationRequestDto;