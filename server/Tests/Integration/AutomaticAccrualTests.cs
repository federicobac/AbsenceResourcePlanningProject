using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Infra;
using LinqToDB;
using Microsoft.Extensions.DependencyInjection;
using Service;
using Service.RequestDtos;
using Service.Security;
using Service.Utils;

namespace Tests.Integration;

public class AutomaticAccrualTests
{
    [Fact]
    public void Startup_PostsCompletedMonth_ButNotCurrentMonth()
    {
        using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient(); // Starts the API, seeder and automatic accrual.
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MyDatabaseConnection>();

        var employeeId = db.Users.Single(u => u.Role == UserRoles.Employee).UserId;
        var completedMonth = LastCompletedMonth();
        var currentMonth = completedMonth.AddMonths(1);
        var reference = $"ACCRUAL:{completedMonth:yyyy-MM}";
        var accountIds = db.HolidayAccounts
            .Where(a => a.UserId == employeeId)
            .Select(a => a.HolidayAccountId)
            .ToList();

        Assert.True(db.AccrualPostingMonths.Any(m =>
            m.UserId == employeeId && m.MonthStart == completedMonth));

        var entries = db.HolidayAccountEntries
            .Where(e => accountIds.Contains(e.HolidayAccountId) &&
                        e.EntryType == HolidayAccountEntry.Accrual &&
                        e.ReferenceId == reference)
            .ToList();

        Assert.NotEmpty(entries);
        Assert.All(entries, e => Assert.True(e.Hours > 0));

        Assert.False(db.AccrualPostingMonths.Any(m =>
            m.UserId == employeeId && m.MonthStart == currentMonth));
    }

    [Fact]
    public async Task AccountRead_PostsMissingMonth_WithoutDuplicates()
    {
        using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();
        var completedMonth = LastCompletedMonth();
        var reference = $"ACCRUAL:{completedMonth:yyyy-MM}";
        string employeeId;
        List<string> accountIds;

        // Simulate a month that still needs processing, after the API has started.
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MyDatabaseConnection>();
            employeeId = db.Users.Single(u => u.Role == UserRoles.Employee).UserId;
            accountIds = db.HolidayAccounts
                .Where(a => a.UserId == employeeId)
                .Select(a => a.HolidayAccountId)
                .ToList();

            db.HolidayAccountEntries
                .Where(e => accountIds.Contains(e.HolidayAccountId) &&
                            e.EntryType == HolidayAccountEntry.Accrual &&
                            e.ReferenceId == reference)
                .Delete();

            db.AccrualPostingMonths
                .Where(m => m.UserId == employeeId && m.MonthStart == completedMonth)
                .Delete();
        }

        await AuthenticateEmployeeAsync(client);

        using (var response = await client.GetAsync("/api/HolidayAccount/me"))
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        List<string> postedEntryIds;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MyDatabaseConnection>();

            Assert.Equal(1, db.AccrualPostingMonths.Count(m =>
                m.UserId == employeeId && m.MonthStart == completedMonth));

            postedEntryIds = db.HolidayAccountEntries
                .Where(e => accountIds.Contains(e.HolidayAccountId) &&
                            e.EntryType == HolidayAccountEntry.Accrual &&
                            e.ReferenceId == reference)
                .Select(e => e.HolidayAccountEntryId)
                .OrderBy(id => id)
                .ToList();

            Assert.NotEmpty(postedEntryIds);
        }

        // A second read must not create another completion record or ledger entry.
        using (var response = await client.GetAsync("/api/HolidayAccount/me"))
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MyDatabaseConnection>();
            Assert.Equal(1, db.AccrualPostingMonths.Count(m =>
                m.UserId == employeeId && m.MonthStart == completedMonth));

            var entryIdsAfterSecondRead = db.HolidayAccountEntries
                .Where(e => accountIds.Contains(e.HolidayAccountId) &&
                            e.EntryType == HolidayAccountEntry.Accrual &&
                            e.ReferenceId == reference)
                .Select(e => e.HolidayAccountEntryId)
                .OrderBy(id => id)
                .ToList();

            Assert.Equal(postedEntryIds, entryIdsAfterSecondRead);
        }
    }

    private static DateOnly LastCompletedMonth()
    {
        var today = DanishDate.Today();
        return new DateOnly(today.Year, today.Month, 1).AddMonths(-1);
    }

    private static async Task AuthenticateEmployeeAsync(HttpClient client)
    {
        using var loginResponse = await client.PostAsJsonAsync(
            "/api/User/login",
            new LoginRequestDto
            {
                Username = "employee",
                Password = "IntegrationEmployee123!"
            });

        loginResponse.EnsureSuccessStatusCode();
        var login = await loginResponse.Content.ReadFromJsonAsync<LoginResponseDto>();
        Assert.NotNull(login);

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", login.Token);
    }
}
