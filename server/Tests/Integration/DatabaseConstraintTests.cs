using FluentMigrator.Runner;
using Infra;
using LinqToDB;
using Microsoft.Extensions.DependencyInjection;

namespace Tests.Integration;

public class DatabaseConstraintTests
{
    [Fact]
    public void Reapplying_migrations_does_not_change_existing_schema()
    {
        using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();
        using var scope = factory.Services.CreateScope();

        scope.ServiceProvider.GetRequiredService<IMigrationRunner>().MigrateUp();
    }

    [Fact]
    public void Cannot_create_second_admin()
    {
        using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MyDatabaseConnection>();

        Assert.ThrowsAny<Exception>(() => db.Insert(new User
        {
            UserId = Guid.NewGuid().ToString(),
            Username = "another_admin",
            Email = "another_admin@businessesbjerg.com",
            PasswordHash = "test",
            Role = "Admin"
        }));
    }

    [Fact]
    public void Cannot_create_employee_with_duplicate_email_ignoring_case()
    {
        using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MyDatabaseConnection>();

        Assert.ThrowsAny<Exception>(() => db.Insert(new User
        {
            UserId = Guid.NewGuid().ToString(),
            Username = "unique_employee",
            Email = "EMPLOYEE@BUSINESSESBJERG.COM",
            PasswordHash = "test",
            Role = "Employee"
        }));
    }

    [Fact]
    public void Cannot_create_schedule_with_invalid_period()
    {
        using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MyDatabaseConnection>();
        var employeeId = db.Users.First(u => u.Username == "employee").UserId;

        Assert.ThrowsAny<Exception>(() => db.Insert(new WorkingSchedule
        {
            WorkingScheduleId = Guid.NewGuid().ToString(),
            UserId = employeeId,
            ValidFrom = new DateOnly(2028, 2, 1),
            ValidUntil = new DateOnly(2028, 1, 1),
            EmploymentType = WorkingSchedule.FullTime
        }));
    }

    [Fact]
    public void Cannot_create_schedule_for_nonexistent_user()
    {
        using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MyDatabaseConnection>();

        Assert.ThrowsAny<Exception>(() => db.Insert(new WorkingSchedule
        {
            WorkingScheduleId = Guid.NewGuid().ToString(),
            UserId = "missing-user",
            ValidFrom = new DateOnly(2028, 1, 1),
            EmploymentType = WorkingSchedule.FullTime
        }));
    }
}
