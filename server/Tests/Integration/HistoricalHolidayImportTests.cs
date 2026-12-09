using Infra;
using Microsoft.Extensions.DependencyInjection;
using Service;

namespace Tests.Integration;

public class HistoricalHolidayImportTests
{
    [Fact]
    public async Task HistoricalYear_ImportsThroughV3Mock()
    {
        using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();
        using var scope = factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<HolidayDateService>();
        var db = scope.ServiceProvider.GetRequiredService<MyDatabaseConnection>();

        await service.EnsurePublicHolidaysAsync(
            new DateOnly(2024, 1, 1), new DateOnly(2024, 12, 31));

        Assert.Contains(db.PublicHolidayImportYears, y => y.Year == 2024);
        Assert.Contains(db.HolidayDates, h =>
            h.Date == new DateOnly(2024, 1, 1) && h.Type == "Public");
    }
}