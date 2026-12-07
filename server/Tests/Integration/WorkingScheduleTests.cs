using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Infra;
using Microsoft.Extensions.DependencyInjection;
using Service;
using Service.RequestDtos;
using Service.Security;
using Service.Utils;

namespace Tests.Integration;

public class WorkingScheduleTests
{
    [Fact]
    public async Task CreateSchedule_ClosesPreviousOpenEndedSchedule()
    {
        using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();
        await AuthenticateAdminAsync(client);

        var employeeId = GetEmployeeId(factory);
        var start = NextYearStart();

        using var createResponse = await client.PostAsJsonAsync(
            $"/api/WorkingSchedule/{employeeId}", NewSchedule(start));

        Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);

        using var historyResponse = await client.GetAsync(
            $"/api/WorkingSchedule/{employeeId}");

        Assert.Equal(HttpStatusCode.OK, historyResponse.StatusCode);
        var history = await historyResponse.Content
            .ReadFromJsonAsync<List<WorkingScheduleDto>>();

        Assert.NotNull(history);
        Assert.Equal(2, history.Count);
        Assert.Equal(start, history[0].ValidFrom);
        Assert.Null(history[0].ValidUntil);
        Assert.Equal<DateOnly?>(start.AddDays(-1), history[1].ValidUntil);

        // Verify that the previous schedule's end date was persisted.
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MyDatabaseConnection>();
        Assert.Equal<DateOnly?>(start.AddDays(-1), db.WorkingSchedules
            .Single(s => s.UserId == employeeId && s.ValidFrom < start)
            .ValidUntil);
    }

    [Fact]
    public async Task CreateSchedule_OverlappingBoundedSchedule_IsRejected()
    {
        using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();
        await AuthenticateAdminAsync(client);

        var employeeId = GetEmployeeId(factory);
        var start = NextYearStart();
        var end = start.AddMonths(3).AddDays(-1);

        // This explicitly bounded schedule becomes the latest schedule.
        using var firstResponse = await client.PostAsJsonAsync(
            $"/api/WorkingSchedule/{employeeId}", NewSchedule(start, end));
        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        // A later start date is still invalid if it falls inside that schedule.
        using var overlapResponse = await client.PostAsJsonAsync(
            $"/api/WorkingSchedule/{employeeId}", NewSchedule(start.AddMonths(1)));
        Assert.Equal(HttpStatusCode.BadRequest, overlapResponse.StatusCode);

        using var historyResponse = await client.GetAsync(
            $"/api/WorkingSchedule/{employeeId}");
        Assert.Equal(HttpStatusCode.OK, historyResponse.StatusCode);

        var history = await historyResponse.Content
            .ReadFromJsonAsync<List<WorkingScheduleDto>>();
        Assert.NotNull(history);
        Assert.Equal(2, history.Count);
        Assert.Equal(start, history[0].ValidFrom);
        Assert.Equal<DateOnly?>(end, history[0].ValidUntil);
        Assert.Equal<DateOnly?>(start.AddDays(-1), history[1].ValidUntil);
    }

    private static DateOnly NextYearStart() =>
        new(DanishDate.Today().Year + 1, 1, 1);

    private static CreateWorkingScheduleRequestDto NewSchedule(
        DateOnly validFrom, DateOnly? validUntil = null) => new()
    {
        ValidFrom = validFrom,
        ValidUntil = validUntil,
        EmploymentType = WorkingSchedule.FullTime,
        MondayFrom = new TimeOnly(9, 0),
        MondayTo = new TimeOnly(16, 30),
        TuesdayFrom = new TimeOnly(9, 0),
        TuesdayTo = new TimeOnly(16, 30),
        WednesdayFrom = new TimeOnly(9, 0),
        WednesdayTo = new TimeOnly(16, 30),
        ThursdayFrom = new TimeOnly(9, 0),
        ThursdayTo = new TimeOnly(16, 30),
        FridayFrom = new TimeOnly(9, 0),
        FridayTo = new TimeOnly(16, 0)
    };

    private static string GetEmployeeId(TestWebApplicationFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MyDatabaseConnection>();
        return db.Users.Single(u => u.Role == UserRoles.Employee).UserId;
    }

    private static async Task AuthenticateAdminAsync(HttpClient client)
    {
        using var loginResponse = await client.PostAsJsonAsync(
            "/api/User/login", new LoginRequestDto
            {
                Username = "admin",
                Password = "IntegrationAdmin123!"
            });

        loginResponse.EnsureSuccessStatusCode();
        var login = await loginResponse.Content.ReadFromJsonAsync<LoginResponseDto>();
        Assert.NotNull(login);

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", login.Token);
    }
}
