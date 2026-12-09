using API.Extensions;
using API.Utils;
using API.Testing;
using FluentMigrator.Runner;
using Service;
using Service.Security;

var builder = WebApplication.CreateBuilder(args);

var jwtSettings = builder.Configuration
    .GetSection(JwtSettings.SectionName)
    .Get<JwtSettings>() ?? new JwtSettings();

jwtSettings.Validate();

builder.Services.AddJwtAuthentication(jwtSettings);
builder.Services.AddAuthorization();

builder.Services.AddDatabase(builder.Configuration, builder.Environment);
builder.Services.AddDatabaseMigrations(builder.Configuration, builder.Environment);
builder.Services.AddScoped<Seeder>();

builder.Services.AddServiceLayer(jwtSettings);

if (builder.Environment.IsEnvironment("E2E"))
    builder.Services.AddHttpClient<HolidayDateService>()
        .ConfigurePrimaryHttpMessageHandler(
            () => new E2EPublicHolidayHandler());

builder.Services.AddControllers();
builder.Services.AddOpenApiDocumentation();

builder.Services.AddCors();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<MyExceptionHandler>();

var app = builder.Build();

var migrateOnly = builder.Configuration.GetValue<bool>("migrate");
using (var scope = app.Services.CreateScope())
{
    // During development/testing migrate before seeding. In production the
    // Fly release command invokes --migrate=true once before normal startup.
    if (!app.Environment.IsProduction() || migrateOnly)
        scope.ServiceProvider.GetRequiredService<IMigrationRunner>().MigrateUp();

    if (!migrateOnly)
        scope.ServiceProvider.GetRequiredService<Seeder>().Seed();
}

if (migrateOnly)
    return;

await app.InitializePublicHolidaysAsync();

app.InitializeAutomaticAccrual();

app.UseExceptionHandler();

app.UseCors(config =>
    config.WithOrigins("http://localhost:3000")
        .AllowAnyHeader()
        .AllowAnyMethod());

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.UseOpenApi();
app.UseSwaggerUi();
app.Run();

// Accessible entry-point type to locate the app for testing
public partial class Program { }