using System.Net;
using System.Net.Http.Json;
using Service;

namespace API.Testing;

// Only registered when ASPNETCORE_ENVIRONMENT=E2E.
public sealed class E2EPublicHolidayHandler : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var yearText = request.RequestUri?.Segments.LastOrDefault()?.TrimEnd('/');

        if (!int.TryParse(yearText, out var year) || year is < 1 or > 9999)
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.BadRequest));

        var holidays = new[]
        {
            new NagerHolidayResponse(
                new DateOnly(year, 1, 1),
                "New Year's Day",
                true,
                ["Public"])
        };

        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(holidays)
        });
    }
}