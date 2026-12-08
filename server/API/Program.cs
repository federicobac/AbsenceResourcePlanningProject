using API.Extensions;
using API.Utils;
using API.Testing;
using Infra;
using LinqToDB;
using LinqToDB.Mapping;
using Service;
using Service.Security;

var builder = WebApplication.CreateBuilder(args);

var mappingSchema = new MappingSchema();

mappingSchema.SetConverter<DateTime, TimeOnly>(
    dt => TimeOnly.FromDateTime(dt));

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? (builder.Environment.IsEnvironment("E2E") 
        ? throw new InvalidOperationException("E2E requires ConnectionStrings:Default")
        : "Data Source=../Infra/db.db");

var options = new DataOptions<MyDatabaseConnection>(
    new DataOptions()
        .UseSQLite(connectionString)
        .UseMappingSchema(mappingSchema));

var jwtSettings = builder.Configuration
    .GetSection(JwtSettings.SectionName)
    .Get<JwtSettings>() ?? new JwtSettings();

jwtSettings.Validate();

builder.Services.AddJwtAuthentication(jwtSettings);
builder.Services.AddAuthorization();

builder.Services.AddScoped<MyDatabaseConnection>(_ => new MyDatabaseConnection(options));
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

using (var scope = app.Services.CreateScope())
{
    var seeder = scope.ServiceProvider.GetRequiredService<Seeder>();
    seeder.Seed();
}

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