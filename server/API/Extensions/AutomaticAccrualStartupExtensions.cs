using Service;

namespace API.Extensions;

public static class AutomaticAccrualStartupExtensions
{
    public static void InitializeAutomaticAccrual(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();

        try
        {
            scope.ServiceProvider
                .GetRequiredService<AutomaticHolidayAccrualService>()
                .EnsureAllEmployees();
        }
        catch (Exception ex)
        {
            app.Logger.LogWarning(
                ex,
                "Automatic accrual initialization failed");
        }
    }
}