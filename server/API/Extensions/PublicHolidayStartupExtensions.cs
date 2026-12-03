using Service;
using Service.Utils;

namespace API.Extensions;

public static class PublicHolidayStartupExtensions
{
    public static async Task InitializePublicHolidaysAsync(
        this WebApplication app)
    {
        using var scope = app.Services.CreateScope();

        var service = scope.ServiceProvider
            .GetRequiredService<HolidayDateService>();

        var year = DanishDate.Today().Year;

        try
        {
            await service.EnsurePublicHolidaysAsync(
                new DateOnly(year, 1, 1),
                new DateOnly(year + 1, 12, 31));
        }
        catch (Exception ex)
        {
            app.Logger.LogWarning(
                ex,
                "Automatic public holiday initialization failed");
        }
    }
}