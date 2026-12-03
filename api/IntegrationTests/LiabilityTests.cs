using System.Net;
using System.Net.Http.Json;
using Business;

namespace IntegrationTests;

// Today is 15 June 2026 in these tests (FixedDateApiFactory).
public class LiabilityTests(FixedDateApiFactory factory) : IClassFixture<FixedDateApiFactory>
{
    [Fact]
    public async Task Accounting_sees_the_liability_in_DKK()
    {
        var accounting = await CreateUserAsync("liab-acc1@example.com", Roles.Accounting);
        var id = await IdOfAsync("liab-emp1@example.com", Roles.Employee);
        await accounting.PutAsJsonAsync($"/api/employees/{id}", new EmployeeRequest("Gorm", new DateOnly(2026, 5, 1), null));
        await accounting.PostAsJsonAsync($"/api/employees/{id}/salaries", new SalaryRequest(new DateOnly(2026, 5, 1), 40000));

        var liability = await accounting.GetFromJsonAsync<LiabilityResponse>("/api/liability");

        // Only May is finished: 40,000 × 12.5%, 40,000 × (1% + 1.48%) and 40,000 × 2.5%.
        var gorm = liability!.Employees.Single(e => e.Name == "Gorm");
        Assert.Equal(5000m, gorm.Weeks1To5);
        Assert.Equal(992m, gorm.Supplement);
        Assert.Equal(1000m, gorm.Week6);
        Assert.Equal(6992m, gorm.Total);
        Assert.Equal(liability.Employees.Sum(e => e.Total), liability.Total);
    }

    [Fact]
    public async Task Only_accounting_and_admins_may_see_it()
    {
        var employee = await CreateUserAsync("liab-emp2@example.com", Roles.Employee);
        var admin = await factory.LoginAsAdminAsync();

        var asEmployee = await employee.GetAsync("/api/liability");
        var asAdmin = await admin.GetAsync("/api/liability");

        Assert.Equal(HttpStatusCode.Forbidden, asEmployee.StatusCode);
        Assert.Equal(HttpStatusCode.OK, asAdmin.StatusCode);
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
