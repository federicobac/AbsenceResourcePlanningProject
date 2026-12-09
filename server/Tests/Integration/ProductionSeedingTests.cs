using API.Utils;
using Infra;
using LinqToDB;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Service;
using Service.Security;

namespace Tests.Integration;

public class ProductionSeedingTests
{
    [Fact]
    public void RunningSeederAgain_DoesNotReplaceSystemUsersOrDefaults()
    {
        using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MyDatabaseConnection>();
        var seeder = scope.ServiceProvider.GetRequiredService<Seeder>();

        var admin = db.Users.Single(u => u.Role == UserRoles.Admin);
        var accountant = db.Users.Single(u => u.Role == UserRoles.Accountant);
        var globalRuleId = db.GlobalRuleSets.Single().GlobalRuleSetId;
        var presetPeriodId = db.RulePresetPeriods.Single().RulePresetPeriodId;
        var employeeCount = db.Users.Count(u => u.Role == UserRoles.Employee);

        seeder.Seed();
        seeder.Seed();

        Assert.Equal(admin.UserId, db.Users.Single(u => u.Role == UserRoles.Admin).UserId);
        Assert.Equal(admin.PasswordHash, db.Users.Single(u => u.Role == UserRoles.Admin).PasswordHash);
        Assert.Equal(accountant.UserId, db.Users.Single(u => u.Role == UserRoles.Accountant).UserId);
        Assert.Equal(accountant.PasswordHash, db.Users.Single(u => u.Role == UserRoles.Accountant).PasswordHash);
        Assert.Equal(globalRuleId, db.GlobalRuleSets.Single().GlobalRuleSetId);
        Assert.Equal(presetPeriodId, db.RulePresetPeriods.Single().RulePresetPeriodId);
        Assert.Equal(employeeCount, db.Users.Count(u => u.Role == UserRoles.Employee));
    }

    [Fact]
    public void ProductionBootstrap_RequiresCredentialsForMissingAdmin()
    {
        using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MyDatabaseConnection>();

        db.Users.Where(u => u.Role == UserRoles.Admin).Delete();

        var seeder = CreateProductionSeeder(scope.ServiceProvider, new ConfigurationBuilder().Build());
        var error = Assert.Throws<InvalidOperationException>(() => seeder.Seed());
        Assert.Contains("SeedAdmin:Email", error.Message);
        Assert.Empty(db.Users.Where(u => u.Role == UserRoles.Admin));
    }

    [Fact]
    public void ProductionSeeding_NeverChangesExistingSystemCredentials()
    {
        using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MyDatabaseConnection>();

        var admin = db.Users.Single(u => u.Role == UserRoles.Admin);
        var accountant = db.Users.Single(u => u.Role == UserRoles.Accountant);

        var newConfig = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["SeedAdmin:Email"] = "changed-admin@businessesbjerg.com",
                ["SeedAdmin:Password"] = "DoNotReplaceAdmin123!",
                ["SeedAccountant:Email"] = "changed-accountant@businessesbjerg.com",
                ["SeedAccountant:Password"] = "DoNotReplaceAccountant123!"
            }).Build();

        CreateProductionSeeder(scope.ServiceProvider, newConfig).Seed();

        var persistedAdmin = db.Users.Single(u => u.Role == UserRoles.Admin);
        var persistedAccountant = db.Users.Single(u => u.Role == UserRoles.Accountant);
        Assert.Equal(admin.UserId, persistedAdmin.UserId);
        Assert.Equal(admin.Email, persistedAdmin.Email);
        Assert.Equal(admin.PasswordHash, persistedAdmin.PasswordHash);
        Assert.Equal(accountant.UserId, persistedAccountant.UserId);
        Assert.Equal(accountant.Email, persistedAccountant.Email);
        Assert.Equal(accountant.PasswordHash, persistedAccountant.PasswordHash);
    }

    [Fact]
    public void ProductionSeeding_DoesNotCreateExampleEmployee()
    {
        using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MyDatabaseConnection>();

        // The testing environment seeds a demonstration Employee. Remove that
        // fixture (and its dependent data) before simulating production seeding.
        var employeeId = db.Users.Single(u => u.Role == UserRoles.Employee).UserId;
        var accountIds = db.HolidayAccounts
            .Where(a => a.UserId == employeeId)
            .Select(a => a.HolidayAccountId)
            .ToArray();

        db.HolidayAccountEntries.Where(e => accountIds.Contains(e.HolidayAccountId)).Delete();
        db.AccrualPostingMonths.Where(p => p.UserId == employeeId).Delete();
        db.HolidayAccounts.Where(a => a.UserId == employeeId).Delete();
        db.WorkingSchedules.Where(s => s.UserId == employeeId).Delete();
        db.Users.Where(u => u.UserId == employeeId).Delete();

        var config = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["SeedEmployee:Email"] = "example@businessesbjerg.com",
                ["SeedEmployee:Password"] = "WouldBeDemo123!"
            }).Build();

        CreateProductionSeeder(scope.ServiceProvider, config).Seed();

        Assert.False(db.Users.Any(u => u.Role == UserRoles.Employee));
        Assert.Single(db.Users.Where(u => u.Role == UserRoles.Admin));
        Assert.Single(db.Users.Where(u => u.Role == UserRoles.Accountant));
    }

    private static Seeder CreateProductionSeeder(IServiceProvider provider, IConfiguration config) =>
        new(
            provider.GetRequiredService<MyDatabaseConnection>(),
            provider.GetRequiredService<IPasswordHasher>(),
            config,
            new ProductionEnvironment(),
            provider.GetRequiredService<HolidayAccountService>());

    private sealed class ProductionEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Production;
        public string ApplicationName { get; set; } = "API";
        public string ContentRootPath { get; set; } = Path.GetTempPath();
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
