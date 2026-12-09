using Infra;
using Microsoft.Data.Sqlite;
using LinqToDB;
using LinqToDB.Mapping;

namespace API.Extensions;

public static class DatabaseExtensions
{
    public static IServiceCollection AddDatabase(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var (provider, connectionString) = Resolve(configuration, environment);

        var mappingSchema = new MappingSchema();
        mappingSchema.SetConverter<DateTime, TimeOnly>(
            value => TimeOnly.FromDateTime(value));

        var options = new DataOptions().UseMappingSchema(mappingSchema);
        options = provider.ToLowerInvariant() switch
        {
            "sqlite" => options.UseSQLite(connectionString),
            "postgresql" => options.UsePostgreSQL(connectionString),
            _ => throw new InvalidOperationException(
                $"Unsupported database provider: {provider}")
        };

        var dbOptions = new DataOptions<MyDatabaseConnection>(options);
        services.AddScoped(_ => new MyDatabaseConnection(dbOptions));
        return services;
    }

    public static (string Provider, string ConnectionString) Resolve(
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var provider = configuration["Database:Provider"]
            ?? throw new InvalidOperationException("Database:Provider is required.");

        if (environment.IsProduction() &&
            !provider.Equals("PostgreSQL", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Production requires PostgreSQL.");

        var connectionString = configuration.GetConnectionString("Default");

        // Preserve the existing local database and the test factory's SQLite override.
        if (string.IsNullOrWhiteSpace(connectionString) &&
            provider.Equals("SQLite", StringComparison.OrdinalIgnoreCase))
        {
            if (environment.IsDevelopment())
                connectionString = "Data Source=../Infra/db.db";
            else if (environment.IsEnvironment("Testing"))
                connectionString = "Data Source=:memory:";
        }

        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException(
                "ConnectionStrings:Default is required for this database and environment.");

        // SQLite does not enforce foreign keys unless enabled on each connection.
        if (provider.Equals("SQLite", StringComparison.OrdinalIgnoreCase))
        {
            connectionString = new SqliteConnectionStringBuilder(connectionString)
            {
                ForeignKeys = true
            }.ToString();
        }

        return (provider, connectionString);
    }
}
