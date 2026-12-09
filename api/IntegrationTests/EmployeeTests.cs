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
