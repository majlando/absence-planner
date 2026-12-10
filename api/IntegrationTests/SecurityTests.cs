using System.Net;
using System.Net.Http.Json;
using Business;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace IntegrationTests;

// The security check: who may use what.
public class SecurityTests(FixedDateApiFactory factory) : IClassFixture<FixedDateApiFactory>
{
    [Fact]
    public void Only_health_and_login_are_open_to_everyone()
    {
        // Act: All endpoints marked AllowAnonymous. Everything else needs login.
        var open = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(e => e.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            .Select(e => e.RoutePattern.RawText)
            .Order()
            .ToList();

        // Assert
        Assert.Equal(["/api/auth/login", "/api/health"], open);
    }

    [Fact]
    public async Task Employee_cant_see_other_employees_data()
    {
        // Arrange
        var (employee, _) = await EmployeeAsync("s1@example.com");
        var (other, otherId) = await EmployeeAsync("s1b@example.com");
        var created = await other.PostAsJsonAsync("/api/requests",
            new NewRequest(HolidayAccounts.Weeks1To5, new DateOnly(2026, 8, 3), new DateOnly(2026, 8, 7)));
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);

        // Act and assert: every URL gives 403
        string[] forbidden =
        [
            $"/api/employees/{otherId}",
            $"/api/balances/{otherId}",
            "/api/employees",
            "/api/balances",
            "/api/users",
            "/api/requests/pending",
        ];
        foreach (var url in forbidden)
        {
            var response = await employee.GetAsync(url);
            Assert.True(response.StatusCode == HttpStatusCode.Forbidden, $"{url} gave {response.StatusCode}");
        }

        // Act and assert: "My requests" only has the employee's own requests.
        var mine = await employee.GetFromJsonAsync<List<RequestResponse>>("/api/requests/mine");
        Assert.Empty(mine!);
    }

    [Fact]
    public async Task Employee_sees_colleagues_in_the_holiday_overview()
    {
        // Arrange
        var (employee, _) = await EmployeeAsync("s2@example.com");
        var (other, otherId) = await EmployeeAsync("s2b@example.com");
        await other.PostAsJsonAsync("/api/requests",
            new NewRequest(HolidayAccounts.Weeks1To5, new DateOnly(2026, 9, 7), new DateOnly(2026, 9, 11)));

        // Act
        var response = await employee.GetAsync("/api/requests?from=2026-09-01&to=2026-09-30");

        // Assert: the colleague's holiday is there, with names and dates but no hours or comments.
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var overview = await response.Content.ReadFromJsonAsync<List<OverviewResponse>>();
        Assert.Contains(overview!, r => r.UserId == otherId && r.StartDate == new DateOnly(2026, 9, 7));
        var json = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("hours", json);
        Assert.DoesNotContain("comment", json);
    }

    // Creates a full-time employee who started on 1 January 2025, logs in as them and returns the id too.
    private async Task<(HttpClient Client, Guid Id)> EmployeeAsync(string email)
    {
        var admin = await factory.LoginAsAdminAsync();
        await admin.PostAsJsonAsync("/api/users", new CreateUserRequest(email, "secret123", Roles.Employee));
        var users = await admin.GetFromJsonAsync<List<UserResponse>>("/api/users");
        var id = users!.Single(u => u.Email == email).Id;
        await admin.PutAsJsonAsync($"/api/employees/{id}", new EmployeeRequest("Anna", new DateOnly(2025, 1, 1), null));
        return (await factory.LoginAsync(email, "secret123"), id);
    }
}
