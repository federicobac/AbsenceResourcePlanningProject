using System.Net;
using Infra;
using Microsoft.Extensions.DependencyInjection;
using Service.Security;

namespace Tests.Integration;

public class ApiSmokeTests
{
    [Fact]
    public async Task GetMe_WithoutToken_ReturnsUnauthorized()
    {
        using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/User/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public void Startup_SeedsIsolatedDatabase()
    {
        using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient(); // Starts Program.cs and the Seeder.
        using var scope = factory.Services.CreateScope();
        using var db = scope.ServiceProvider.GetRequiredService<MyDatabaseConnection>();

        Assert.Contains(db.Users, user => user.Role == UserRoles.Admin);
        Assert.Contains(db.Users, user => user.Role == UserRoles.Employee);
        Assert.NotEmpty(db.RulePresets);
    }
}