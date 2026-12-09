using FluentMigrator.Runner;
using Infra.Migrations;

namespace API.Extensions;

public static class DatabaseMigrationExtensions
{
    public static IServiceCollection AddDatabaseMigrations(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var (provider, connectionString) = DatabaseExtensions.Resolve(configuration, environment);

        services.AddFluentMigratorCore()
            .ConfigureRunner(runner =>
            {
                if (provider.Equals("SQLite", StringComparison.OrdinalIgnoreCase))
                    runner.AddSQLite();
                else
                    runner.AddPostgres();

                runner.WithGlobalConnectionString(connectionString)
                    .ScanIn(typeof(InitialSchema).Assembly).For.Migrations();
            })
            .AddLogging(logging => logging.AddFluentMigratorConsole());

        return services;
    }
}