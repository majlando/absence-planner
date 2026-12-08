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
        var accounting = await CreateUserAsync("acc1@example.com", Roles.Accounting);
        var id = await EmployeeAsync(accounting, "emp1@example.com", new DateOnly(2025, 1, 1), new DateOnly(2025, 12, 31));

        var balances = await accounting.GetFromJsonAsync<List<BalanceResponse>>($"/api/balances/{id}");

        // Weeks 1–5 from Jan–Aug 2025 expired on 31 Dec 2025, so they are not shown.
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
    public async Task The_current_month_is_not_earned_yet()
    {
        var accounting = await CreateUserAsync("acc2@example.com", Roles.Accounting);
        var id = await EmployeeAsync(accounting, "emp2@example.com", new DateOnly(2026, 5, 1), null);

        var balances = await accounting.GetFromJsonAsync<List<BalanceResponse>>($"/api/balances/{id}");

        // Only May. June isn't finished.
        Assert.Equal(15.392m, balances!.Single(b => b.Account == HolidayAccounts.Weeks1To5).Earned);
        Assert.Equal(3.083m, balances!.Single(b => b.Account == HolidayAccounts.Week6).Earned);
    }

    [Fact]
    public async Task Earned_holiday_is_never_added_twice()
    {
        var accounting = await CreateUserAsync("acc3@example.com", Roles.Accounting);
        var id = await EmployeeAsync(accounting, "emp3@example.com", new DateOnly(2026, 5, 1), null);

        await accounting.GetAsync($"/api/balances/{id}");
        await accounting.GetAsync("/api/balances");
        var balances = await accounting.GetFromJsonAsync<List<BalanceResponse>>($"/api/balances/{id}");

        Assert.Equal(15.392m, balances!.Single(b => b.Account == HolidayAccounts.Weeks1To5).Earned);
    }

    [Fact]
    public async Task Earned_holiday_is_calculated_again_when_the_start_date_changes()
    {
        var accounting = await CreateUserAsync("acc9@example.com", Roles.Accounting);
        var id = await EmployeeAsync(accounting, "emp9@example.com", new DateOnly(2026, 4, 1), null);
        await accounting.GetAsync($"/api/balances/{id}"); // saves April and May

        // The start date was a typo: it should have been 1 May.
        await accounting.PutAsJsonAsync($"/api/employees/{id}", new EmployeeRequest("Anna", new DateOnly(2026, 5, 1), null));
        var balances = await accounting.GetFromJsonAsync<List<BalanceResponse>>($"/api/balances/{id}");

        Assert.Equal(15.392m, balances!.Single(b => b.Account == HolidayAccounts.Weeks1To5).Earned); // only May
        Assert.Equal(3.083m, balances!.Single(b => b.Account == HolidayAccounts.Week6).Earned);
    }

    [Fact]
    public async Task Earned_holiday_is_calculated_again_when_a_schedule_starts_in_the_past()
    {
        var accounting = await CreateUserAsync("acc10@example.com", Roles.Accounting);
        var id = await EmployeeAsync(accounting, "emp10@example.com", new DateOnly(2026, 4, 1), null);
        await accounting.GetAsync($"/api/balances/{id}"); // saves April and May, full time

        // Half time (18.5 hours) from 1 May.
        await accounting.PostAsJsonAsync($"/api/employees/{id}/schedules",
            new ScheduleRequest(new DateOnly(2026, 5, 1), 3.75m, 3.75m, 3.75m, 3.75m, 3.5m));
        var balances = await accounting.GetFromJsonAsync<List<BalanceResponse>>($"/api/balances/{id}");

        Assert.Equal(15.392m + 15.392m / 2, balances!.Single(b => b.Account == HolidayAccounts.Weeks1To5).Earned);
    }

    [Fact]
    public async Task Accounting_adds_an_opening_balance_and_a_correction()
    {
        var accounting = await CreateUserAsync("acc4@example.com", Roles.Accounting);
        var id = await EmployeeAsync(accounting, "emp4@example.com", new DateOnly(2026, 5, 1), null);

        var opening = await accounting.PostAsJsonAsync($"/api/balances/{id}/entries",
            new EntryRequest(HolidayAccounts.Weeks1To5, EntryTypes.Opening, new DateOnly(2026, 5, 1), 20));
        var correction = await accounting.PostAsJsonAsync($"/api/balances/{id}/entries",
            new EntryRequest(HolidayAccounts.Weeks1To5, EntryTypes.Correction, new DateOnly(2026, 6, 1), -5.392m));
        var balances = await accounting.GetFromJsonAsync<List<BalanceResponse>>($"/api/balances/{id}");

        Assert.Equal(HttpStatusCode.NoContent, opening.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, correction.StatusCode);
        Assert.Equal(30m, balances!.Single(b => b.Account == HolidayAccounts.Weeks1To5).Remaining); // 15.392 + 20 − 5.392
    }

    [Fact]
    public async Task Invalid_entries_give_400()
    {
        var accounting = await CreateUserAsync("acc5@example.com", Roles.Accounting);
        var id = await EmployeeAsync(accounting, "emp5@example.com", new DateOnly(2026, 5, 1), null);
        var noEmployment = await IdOfAsync("emp5b@example.com", Roles.Employee);

        var zero = await accounting.PostAsJsonAsync($"/api/balances/{id}/entries",
            new EntryRequest(HolidayAccounts.Weeks1To5, EntryTypes.Opening, new DateOnly(2026, 5, 1), 0));
        var earned = await accounting.PostAsJsonAsync($"/api/balances/{id}/entries",
            new EntryRequest(HolidayAccounts.Weeks1To5, EntryTypes.Earned, new DateOnly(2026, 5, 1), 10));
        var notEmployee = await accounting.PostAsJsonAsync($"/api/balances/{noEmployment}/entries",
            new EntryRequest(HolidayAccounts.Weeks1To5, EntryTypes.Opening, new DateOnly(2026, 5, 1), 10));

        Assert.Equal(HttpStatusCode.BadRequest, zero.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, earned.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, notEmployee.StatusCode);
    }

    [Fact]
    public async Task Accounting_and_admins_see_everyone()
    {
        var accounting = await CreateUserAsync("acc6@example.com", Roles.Accounting);
        var admin = await factory.LoginAsAdminAsync();
        await EmployeeAsync(accounting, "emp6@example.com", new DateOnly(2026, 5, 1), null, "Freja");

        var all = await accounting.GetFromJsonAsync<List<EmployeeBalancesResponse>>("/api/balances");
        var asAdmin = await admin.GetAsync("/api/balances");

        Assert.NotEmpty(all!.Single(e => e.Name == "Freja").Balances);
        Assert.Equal(HttpStatusCode.OK, asAdmin.StatusCode);
    }

    [Fact]
    public async Task Employee_sees_only_their_own_balance()
    {
        var accounting = await CreateUserAsync("acc7@example.com", Roles.Accounting);
        var me = await EmployeeAsync(accounting, "emp7@example.com", new DateOnly(2026, 5, 1), null);
        var other = await EmployeeAsync(accounting, "emp7b@example.com", new DateOnly(2026, 5, 1), null);
        var employee = await factory.LoginAsync("emp7@example.com", "secret123");

        var mine = await employee.GetAsync($"/api/balances/{me}");
        var theirs = await employee.GetAsync($"/api/balances/{other}");
        var all = await employee.GetAsync("/api/balances");
        var add = await employee.PostAsJsonAsync($"/api/balances/{me}/entries",
            new EntryRequest(HolidayAccounts.Weeks1To5, EntryTypes.Opening, new DateOnly(2026, 5, 1), 100));

        Assert.Equal(HttpStatusCode.OK, mine.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, theirs.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, all.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, add.StatusCode);
    }

    [Fact]
    public async Task User_without_employment_gives_404()
    {
        var employee = await CreateUserAsync("emp8@example.com", Roles.Employee);
        var id = await IdOfAsync("emp8@example.com", Roles.Employee);

        var response = await employee.GetAsync($"/api/balances/{id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // Creates an employee (full time) and returns the id.
    private async Task<Guid> EmployeeAsync(HttpClient accounting, string email, DateOnly start, DateOnly? end, string name = "Anna")
    {
        var id = await IdOfAsync(email, Roles.Employee);
        await accounting.PutAsJsonAsync($"/api/employees/{id}", new EmployeeRequest(name, start, end));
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
