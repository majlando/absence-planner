using System.Net;
using System.Net.Http.Json;
using Business;

namespace IntegrationTests;

public class EmployeeTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly DateOnly Start = new(2025, 3, 1);

    [Fact]
    public async Task Accounting_registers_an_employee_with_a_schedule()
    {
        // Arrange
        var accounting = await CreateUserAsync("acc1@example.com", Roles.Accounting);
        var id = await IdOfAsync("emp1@example.com", Roles.Employee);

        // Act
        var saved = await accounting.PutAsJsonAsync($"/api/employees/{id}", new EmployeeRequest("Anna Jensen", Start, null));
        var schedule = await accounting.PostAsJsonAsync($"/api/employees/{id}/schedules",
            new ScheduleRequest(new DateOnly(2026, 1, 1), 7.5m, 7.5m, 7.5m, 7.5m, 0));
        var employee = await accounting.GetFromJsonAsync<EmployeeDetailsResponse>($"/api/employees/{id}");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, saved.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, schedule.StatusCode);
        Assert.Equal("Anna Jensen", employee!.Name);
        Assert.Equal(2, employee.Schedules.Count); // the default one and the new one
        var standard = employee.Schedules[0];
        Assert.Equal(37m, standard.Monday + standard.Tuesday + standard.Wednesday + standard.Thursday + standard.Friday);
    }

    [Fact]
    public async Task Invalid_schedule_gives_400()
    {
        // Arrange
        var accounting = await CreateUserAsync("acc8@example.com", Roles.Accounting);
        var id = await IdOfAsync("emp8@example.com", Roles.Employee);
        await accounting.PutAsJsonAsync($"/api/employees/{id}", new EmployeeRequest("Cai", Start, null));

        // Act
        var schedule = await accounting.PostAsJsonAsync($"/api/employees/{id}/schedules",
            new ScheduleRequest(new DateOnly(2026, 1, 1), 25, 0, 0, 0, 0));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, schedule.StatusCode);
    }

    [Fact]
    public async Task The_employee_list_has_only_employee_logins()
    {
        // Arrange
        var accounting = await CreateUserAsync("acc10@example.com", Roles.Accounting);
        await IdOfAsync("emp10@example.com", Roles.Employee);

        // Act
        var list = await accounting.GetFromJsonAsync<List<EmployeeResponse>>("/api/employees");

        // Assert
        Assert.Contains(list!, e => e.Email == "emp10@example.com");
        Assert.DoesNotContain(list!, e => e.Email == "acc10@example.com" || e.Email == ApiFactory.AdminEmail);
    }

    [Fact]
    public async Task Nobody_changes_their_own_employment_or_balance()
    {
        // Arrange: An accounting user who is also an employee. The admin registers them.
        var accounting = await CreateUserAsync("acc9@example.com", Roles.Accounting);
        var id = await IdOfAsync("acc9@example.com", Roles.Accounting);
        var admin = await factory.LoginAsAdminAsync();
        await admin.PutAsJsonAsync($"/api/employees/{id}", new EmployeeRequest("Dorte", Start, null));

        // Act
        var details = await accounting.PutAsJsonAsync($"/api/employees/{id}", new EmployeeRequest("Dorte", new DateOnly(2020, 1, 1), null));
        var schedule = await accounting.PostAsJsonAsync($"/api/employees/{id}/schedules",
            new ScheduleRequest(new DateOnly(2026, 1, 1), 10, 10, 10, 10, 10));
        var entry = await accounting.PostAsJsonAsync($"/api/balances/{id}/entries",
            new EntryRequest(HolidayAccounts.Weeks1To5, EntryTypes.Correction, new DateOnly(2026, 1, 1), 100));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, details.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, schedule.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, entry.StatusCode);
    }

    // Creates a user with the password "secret123" and logs in as them.
    private async Task<HttpClient> CreateUserAsync(string email, string role)
    {
        await IdOfAsync(email, role);
        return await factory.LoginAsync(email, "secret123");
    }

    // Creates the user if needed and returns the id.
    private async Task<Guid> IdOfAsync(string email, string role)
    {
        var admin = await factory.LoginAsAdminAsync();
        await admin.PostAsJsonAsync("/api/users", new CreateUserRequest(email, "secret123", role));
        var users = await admin.GetFromJsonAsync<List<UserResponse>>("/api/users");
        return users!.Single(u => u.Email == email).Id;
    }
}
