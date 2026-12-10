using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Service;
using Service.RequestDtos;
using Service.Security;

namespace Tests.Integration;

public class AuthenticationAuthorizationTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    public AuthenticationAuthorizationTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Theory]
    [InlineData("admin", "IntegrationAdmin123!", UserRoles.Admin)]
    [InlineData("accountant", "IntegrationAccountant123!", UserRoles.Accountant)]
    [InlineData("employee", "IntegrationEmployee123!", UserRoles.Employee)]
    public async Task Login_ValidCredentials_ReturnsTokenAndRole(
        string username, string password, string expectedRole)
    {
        using var client = _factory.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/User/login",
            new LoginRequestDto { Username = username, Password = password });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var login = await response.Content.ReadFromJsonAsync<LoginResponseDto>();
        Assert.NotNull(login);
        Assert.False(string.IsNullOrWhiteSpace(login.Token));
        Assert.Equal(username, login.User.Username);
        Assert.Equal(expectedRole, login.User.Role);
    }

    [Fact]
    public async Task Login_WrongPassword_ReturnsUnauthorized()
    {
        using var client = _factory.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/User/login",
            new LoginRequestDto
            {
                Username = "employee",
                Password = "WrongPassword"
            });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetMe_EmployeeToken_ReturnsEmployee()
    {
        using var client = _factory.CreateClient();
        await AuthenticateAsync(client, "employee", "IntegrationEmployee123!");

        using var response = await client.GetAsync("/api/User/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var user = await response.Content.ReadFromJsonAsync<UserDto>();
        Assert.NotNull(user);
        Assert.Equal("employee", user.Username);
        Assert.Equal(UserRoles.Employee, user.Role);
    }

    [Theory]
    [InlineData("admin", "IntegrationAdmin123!", HttpStatusCode.OK)]
    [InlineData("accountant", "IntegrationAccountant123!", HttpStatusCode.Forbidden)]
    [InlineData("employee", "IntegrationEmployee123!", HttpStatusCode.Forbidden)]
    public async Task GetUsers_RequiresAdminRole(
        string username, string password, HttpStatusCode expectedStatus)
    {
        using var client = _factory.CreateClient();
        await AuthenticateAsync(client, username, password);

        using var response = await client.GetAsync("/api/User/GetUsers");

        Assert.Equal(expectedStatus, response.StatusCode);
    }

    [Theory]
    [InlineData("accountant", "IntegrationAccountant123!", HttpStatusCode.OK)]
    [InlineData("admin", "IntegrationAdmin123!", HttpStatusCode.Forbidden)]
    [InlineData("employee", "IntegrationEmployee123!", HttpStatusCode.Forbidden)]
    public async Task GetEmployees_RequiresAccountantRole(
        string username, string password, HttpStatusCode expectedStatus)
    {
        using var client = _factory.CreateClient();
        await AuthenticateAsync(client, username, password);

        using var response = await client.GetAsync("/api/User/employees");

        Assert.Equal(expectedStatus, response.StatusCode);
    }

    [Fact]
    public async Task GetUsers_PaginatesResults()
    {
        using var client = _factory.CreateClient();
        await AuthenticateAsync(client, "admin", "IntegrationAdmin123!");

        var firstPage = await client.GetFromJsonAsync<PagedUsersDto>(
            "/api/User/GetUsers?page=1&pageSize=2");
        var secondPage = await client.GetFromJsonAsync<PagedUsersDto>(
            "/api/User/GetUsers?page=2&pageSize=2");

        Assert.NotNull(firstPage);
        Assert.NotNull(secondPage);
        Assert.Equal(3, firstPage.TotalCount);
        Assert.Equal(2, firstPage.Items.Count);
        Assert.Single(secondPage.Items);
        Assert.Equal(2, secondPage.Page);
    }

    [Theory]
    [InlineData("ADM", "admin")]
    [InlineData("accountant@businessesbjerg.com", "accountant")]
    public async Task GetUsers_FiltersByUsernameOrEmail(string search, string expectedUsername)
    {
        using var client = _factory.CreateClient();
        await AuthenticateAsync(client, "admin", "IntegrationAdmin123!");

        var result = await client.GetFromJsonAsync<PagedUsersDto>(
            $"/api/User/GetUsers?search={Uri.EscapeDataString(search)}");

        Assert.NotNull(result);
        Assert.Equal(1, result.TotalCount);
        Assert.Equal(expectedUsername, Assert.Single(result.Items).Username);
    }

    private static async Task AuthenticateAsync(
        HttpClient client, string username, string password)
    {
        using var response = await client.PostAsJsonAsync("/api/User/login",
            new LoginRequestDto { Username = username, Password = password });

        response.EnsureSuccessStatusCode();
        var login = await response.Content.ReadFromJsonAsync<LoginResponseDto>();
        Assert.NotNull(login);

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", login.Token);
    }
}