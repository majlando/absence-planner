using System.Net;
using System.Net.Http.Json;
using Business;

namespace IntegrationTests;

// Today is 15 June 2026 in these tests (FixedDateApiFactory).
public class BalanceTests(FixedDateApiFactory factory) : IClassFixture<FixedDateApiFactory>
{
    [Fact]
    public async Task Earned_holiday_is_added_for_each_finished_month()
    {
        // Arrange
        var accounting = await CreateUserAsync("acc1@example.com", Roles.Accounting);
        var id = await EmployeeAsync(accounting, "emp1@example.com", new DateOnly(2025, 1, 1), new DateOnly(2025, 12, 31));

        // Act
        var balances = await accounting.GetFromJsonAsync<List<BalanceResponse>>($"/api/balances/{id}");

        // Assert: Weeks 1–5 from Jan–Aug 2025 expired on 31 Dec 2025, so they are not shown.
        Assert.Collection(balances!,
            b =>
            {
                Assert.Equal(HolidayAccounts.Weeks1To5, b.Account);
                Assert.Equal(new DateOnly(2025, 9, 1), b.PeriodStart);
                Assert.Equal(new DateOnly(2026, 12, 31), b.Expires);
                Assert.Equal(4 * 15.392m, b.Remaining); // September–December
            },
            b =>
            {
                Assert.Equal(HolidayAccounts.Week6, b.Account);
                Assert.Equal(new DateOnly(2026, 5, 1), b.UsableFrom);
                Assert.Equal(new DateOnly(2027, 4, 30), b.Expires);
                Assert.Equal(12 * 3.083m, b.Remaining);
            });
    }

    [Fact]
    public async Task Earned_holiday_is_calculated_again_when_the_start_date_changes()
    {
        // Arrange
        var accounting = await CreateUserAsync("acc9@example.com", Roles.Accounting);
        var id = await EmployeeAsync(accounting, "emp9@example.com", new DateOnly(2026, 4, 1), null);
        await accounting.GetAsync($"/api/balances/{id}"); // saves April and May

        // Act: The start date was a typo: it should have been 1 May.
        await accounting.PutAsJsonAsync($"/api/employees/{id}", new EmployeeRequest("Anna", new DateOnly(2026, 5, 1), null));
        var balances = await accounting.GetFromJsonAsync<List<BalanceResponse>>($"/api/balances/{id}");

        // Assert
        Assert.Equal(15.392m, balances!.Single(b => b.Account == HolidayAccounts.Weeks1To5).Earned); // only May
        Assert.Equal(3.083m, balances!.Single(b => b.Account == HolidayAccounts.Week6).Earned);
    }

    [Fact]
    public async Task Accounting_adds_an_opening_balance_and_a_correction()
    {
        // Arrange
        var accounting = await CreateUserAsync("acc4@example.com", Roles.Accounting);
        var id = await EmployeeAsync(accounting, "emp4@example.com", new DateOnly(2026, 5, 1), null);

        // Act
        var opening = await accounting.PostAsJsonAsync($"/api/balances/{id}/entries",
            new EntryRequest(HolidayAccounts.Weeks1To5, EntryTypes.Opening, new DateOnly(2026, 5, 1), 20));
        var correction = await accounting.PostAsJsonAsync($"/api/balances/{id}/entries",
            new EntryRequest(HolidayAccounts.Weeks1To5, EntryTypes.Correction, new DateOnly(2026, 6, 1), -5.392m));
        var balances = await accounting.GetFromJsonAsync<List<BalanceResponse>>($"/api/balances/{id}");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, opening.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, correction.StatusCode);
        Assert.Equal(30m, balances!.Single(b => b.Account == HolidayAccounts.Weeks1To5).Remaining); // 15.392 + 20 − 5.392
    }

    // Creates an employee (full time) and returns the id.
    private async Task<Guid> EmployeeAsync(HttpClient accounting, string email, DateOnly start, DateOnly? end)
    {
        var id = await IdOfAsync(email, Roles.Employee);
        await accounting.PutAsJsonAsync($"/api/employees/{id}", new EmployeeRequest("Anna", start, end));
        return id;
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
