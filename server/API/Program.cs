using API.Extensions;
using FluentMigrator.Runner;
using API.Testing;
using API.Utils;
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

// Local Bun frontend runs separately; production serves the built React files
// from the API origin and therefore does not need cross-origin access.
if (!app.Environment.IsProduction())
{
    app.UseCors(config =>
        config.WithOrigins("http://localhost:3000")
            .AllowAnyHeader()
            .AllowAnyMethod());
}
else
{
    app.UseDefaultFiles();
    app.UseStaticFiles();
}

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// Enabled for all environments (including Production) so /swagger is accessible
app.UseOpenApi();
app.UseSwaggerUi();

if (app.Environment.IsProduction())
{
    // React Router owns non-file browser paths such as /holidays.
    // Unknown API paths must still return 404 rather than index.html.
    app.MapFallback(async context =>
    {
        if (context.Request.Path.StartsWithSegments("/api") ||
            context.Request.Path.StartsWithSegments("/swagger"))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        context.Response.ContentType = "text/html; charset=utf-8";
        await context.Response.SendFileAsync(
            Path.Combine(app.Environment.WebRootPath!, "index.html"));
    });
}

app.Run();

// Accessible entry-point type to locate the app for testing
public partial class Program { }