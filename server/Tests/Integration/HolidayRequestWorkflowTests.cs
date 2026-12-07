using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Infra;
using Microsoft.Extensions.DependencyInjection;
using Service;
using Service.RequestDtos;
using Service.Utils;

namespace Tests.Integration;

public class HolidayRequestWorkflowTests
{
    [Fact]
    public async Task EmployeeRequest_AccountantApproval_UpdatesStatusAndLedger()
    {
        using var factory = new TestWebApplicationFactory();
        using var employeeClient = factory.CreateClient();
        using var accountantClient = factory.CreateClient();

        await AuthenticateAsync(employeeClient, "employee", "IntegrationEmployee123!");
        await AuthenticateAsync(accountantClient, "accountant", "IntegrationAccountant123!");

        var date = FutureWorkingDay();
        var requestDto = new CreateHolidayRequestRequestDto
        {
            AccountType = HolidayAccount.Statutory,
            StartDate = date,
            EndDate = date,
            Comment = "Integration test"
        };

        using var submitResponse = await employeeClient.PostAsJsonAsync(
            "/api/HolidayRequest/submit", requestDto);

        Assert.Equal(HttpStatusCode.OK, submitResponse.StatusCode);
        var request = await submitResponse.Content.ReadFromJsonAsync<HolidayRequestDto>();
        Assert.NotNull(request);
        Assert.False(string.IsNullOrEmpty(request.HolidayRequestId));
        Assert.Equal(HolidayRequest.Pending, request.Status);
        Assert.True(request.RequestedHours > 0);

        using var pendingResponse = await accountantClient.GetAsync(
            "/api/HolidayRequest/review/pending");
        Assert.Equal(HttpStatusCode.OK, pendingResponse.StatusCode);
        var pending = await pendingResponse.Content.ReadFromJsonAsync<List<HolidayRequestDto>>();
        Assert.NotNull(pending);
        Assert.Contains(pending, r => r.HolidayRequestId == request.HolidayRequestId);

        using var approvalResponse = await accountantClient.PostAsJsonAsync(
            $"/api/HolidayRequest/review/{request.HolidayRequestId}/approve",
            new ApproveHolidayRequestRequestDto
            {
                AuthorizeDebt = false,
                ReviewComment = "Approved in integration test"
            });

        Assert.Equal(HttpStatusCode.OK, approvalResponse.StatusCode);
        var approved = await approvalResponse.Content.ReadFromJsonAsync<HolidayRequestDto>();
        Assert.NotNull(approved);
        Assert.Equal(HolidayRequest.Approved, approved.Status);
        Assert.Equal(request.HolidayRequestId, approved.HolidayRequestId);

        using var myRequestsResponse = await employeeClient.GetAsync(
            "/api/HolidayRequest/me");
        Assert.Equal(HttpStatusCode.OK, myRequestsResponse.StatusCode);
        var myRequests = await myRequestsResponse.Content
            .ReadFromJsonAsync<List<HolidayRequestDto>>();
        Assert.NotNull(myRequests);
        Assert.Contains(myRequests, r =>
            r.HolidayRequestId == request.HolidayRequestId &&
            r.Status == HolidayRequest.Approved);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MyDatabaseConnection>();
        var deductions = db.HolidayAccountEntries
            .Where(e => e.ReferenceId == request.HolidayRequestId &&
                        e.EntryType == HolidayAccountEntry.Deduction)
            .ToList();

        Assert.NotEmpty(deductions);
        Assert.All(deductions, e => Assert.True(e.Hours < 0));
        Assert.Equal(-request.RequestedHours, deductions.Sum(e => e.Hours));

        // A second approval must not create another ledger deduction.
        using var secondApproval = await accountantClient.PostAsJsonAsync(
            $"/api/HolidayRequest/review/{request.HolidayRequestId}/approve",
            new ApproveHolidayRequestRequestDto { AuthorizeDebt = false });

        Assert.Equal(HttpStatusCode.BadRequest, secondApproval.StatusCode);
        Assert.Equal(deductions.Count, db.HolidayAccountEntries.Count(e =>
            e.ReferenceId == request.HolidayRequestId &&
            e.EntryType == HolidayAccountEntry.Deduction));
    }

    [Fact]
    public async Task EmployeeRequest_OverlappingPendingRequest_IsRejected()
    {
        using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();
        await AuthenticateAsync(client, "employee", "IntegrationEmployee123!");

        var date = FutureWorkingDay();
        var request = new CreateHolidayRequestRequestDto
        {
            AccountType = HolidayAccount.Statutory,
            StartDate = date,
            EndDate = date
        };

        using var first = await client.PostAsJsonAsync("/api/HolidayRequest/submit", request);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        using var second = await client.PostAsJsonAsync("/api/HolidayRequest/submit", request);
        Assert.Equal(HttpStatusCode.BadRequest, second.StatusCode);

        using var response = await client.GetAsync("/api/HolidayRequest/me");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var requests = await response.Content.ReadFromJsonAsync<List<HolidayRequestDto>>();
        Assert.NotNull(requests);
        Assert.Single(requests);
    }

    private static DateOnly FutureWorkingDay()
    {
        var date = DanishDate.Today().AddDays(14);
        while (date.DayOfWeek != DayOfWeek.Tuesday ||
               (date.Month == 1 && date.Day == 1))
            date = date.AddDays(1);

        return date;
    }

    private static async Task AuthenticateAsync(
        HttpClient client, string username, string password)
    {
        using var loginResponse = await client.PostAsJsonAsync(
            "/api/User/login", new LoginRequestDto
            {
                Username = username,
                Password = password
            });

        loginResponse.EnsureSuccessStatusCode();
        var login = await loginResponse.Content.ReadFromJsonAsync<LoginResponseDto>();
        Assert.NotNull(login);

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", login.Token);
    }
}
