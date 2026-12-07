using Microsoft.Extensions.DependencyInjection;
using Service.Security;
using Service.Utils;

namespace Service;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddServiceLayer(
        this IServiceCollection services,
        JwtSettings jwtSettings)
    {
        //Configuration
        services.AddSingleton(jwtSettings);
        
        //Security
        services.AddScoped<ITokenService, JwtTokenService>();
        services.AddScoped<IPasswordHasher, Argon2PasswordHasher>();
        
        // Application services
        services.AddScoped<UserService>();
        services.AddHttpClient<HolidayDateService>();
        services.AddScoped<WorkingScheduleService>();
        services.AddScoped<GlobalRuleSetService>();
        services.AddScoped<RulePresetService>();
        services.AddScoped<HolidayAccountService>();
        services.AddScoped<HolidayDeductionService>();
        services.AddScoped<HolidayRequestService>();
        services.AddScoped<HolidayAccrualService>();
        services.AddScoped<HolidayBalanceProjectionService>();
        services.AddScoped<HolidayCancellationService>();
        services.AddScoped<HolidayTransferService>();
        services.AddScoped<EmployeeAbsenceService>();
        services.AddScoped<HolidayCalendarService>();
        services.AddScoped<AutomaticHolidayAccrualService>();
        
        // Application services Utilities
        services.AddScoped<UserRoleValidator>();

        return services;
    }
}