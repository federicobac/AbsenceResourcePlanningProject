using System.Net;
using Service;

namespace API.Testing;

// Only registered when ASPNETCORE_ENVIRONMENT=E2E.
public sealed class E2EPublicHolidayHandler : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var segments = request.RequestUri?.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries) ?? [];
        var historical = segments.Contains("v3");
        var yearText = segments.Length >= 2 ? segments[historical ? ^2 : ^1] : "";

        if (!int.TryParse(yearText, out var year) || year is < 1 or > 9999)
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.BadRequest));

        object holidays = historical
            ? new[] { new NagerV3HolidayResponse(new DateOnly(year, 1, 1), "New Year's Day", true, ["Public"]) }
            : new[] { new NagerHolidayResponse(new DateOnly(year, 1, 1), "New Year's Day", true, ["Public"]) };

        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(holidays)
        });
    }
}