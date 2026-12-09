using System.Net;
using System.Net.Http.Json;
using FluentMigrator.Runner.Processors;
using Infra;
using LinqToDB;
using LinqToDB.Mapping;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Service;

namespace Tests.Integration;

public sealed class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    // Each factory gets a fresh SQLite database, never server/Infra/db.db.
    private readonly string _dbPath = Path.Combine(
        Path.GetTempPath(), $"arp-tests-{Guid.NewGuid():N}.db");

    private string TestConnectionString => $"Data Source={_dbPath};Pooling=False;Foreign Keys=True";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        // FluentMigrator and LINQ to DB must target the SAME temporary file.
        builder.ConfigureAppConfiguration((_, config) =>
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Database:Provider"] = "SQLite",
                ["ConnectionStrings:Default"] = TestConnectionString
            }));

        builder.ConfigureTestServices(services =>
        {
            // WebApplicationFactory applies test config after Program.cs has registered
            // FluentMigrator. Override the runner's already configured connection string
            // so migrations and LINQ to DB use the same isolated SQLite file.
            services.PostConfigure<ProcessorOptions>(options =>
                options.ConnectionString = TestConnectionString);

            services.RemoveAll<MyDatabaseConnection>();

            var mappingSchema = new MappingSchema();
            mappingSchema.SetConverter<DateTime, TimeOnly>(
                value => TimeOnly.FromDateTime(value));

            var options = new DataOptions<MyDatabaseConnection>(
                new DataOptions()
                    .UseSQLite(TestConnectionString)
                    .UseMappingSchema(mappingSchema));

            services.AddScoped(_ => new MyDatabaseConnection(options));

            // Prevent the public holiday startup import from calling the internet.
            services.AddHttpClient<HolidayDateService>()
                .ConfigurePrimaryHttpMessageHandler(
                    () => new TestPublicHolidayHandler());
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing) return;

        foreach (var suffix in new[] { "", "-wal", "-shm" })
            File.Delete(_dbPath + suffix);
    }

    private sealed class TestPublicHolidayHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var finalSegment = request.RequestUri?.Segments.LastOrDefault();
            if (!int.TryParse(finalSegment, out var year))
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));

            // A minimal, deterministic response matching the external API's shape.
            var holidays = new[]
            {
                new
                {
                    date = $"{year}-01-01",
                    name = "New Year's Day",
                    nationalHoliday = true,
                    holidayTypes = new[] { "Public" }
                }
            };

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(holidays)
            });
        }
    }
}
