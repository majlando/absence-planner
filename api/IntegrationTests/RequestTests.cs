using System.Net;
using System.Net.Http.Json;
using Business;

namespace IntegrationTests;

// Today is 15 June 2026 in these tests (FixedDateApiFactory).
// The employees start on 1 January 2025, full time: 138.528 hours of weeks 1–5 holiday (September–May).
public class RequestTests(FixedDateApiFactory factory) : IClassFixture<FixedDateApiFactory>
{
    // Monday 3 August to Friday 7 August 2026: 37 hours.
    private static readonly NewRequest OneWeek =
        new(HolidayAccounts.Weeks1To5, new DateOnly(2026, 8, 3), new DateOnly(2026, 8, 7));

    [Fact]
    public async Task Check_shows_the_cost_and_the_balance_afterwards()
    {
        var (employee, _) = await EmployeeAsync("r1@example.com");

        var check = await (await employee.PostAsJsonAsync("/api/requests/check", OneWeek))
            .Content.ReadFromJsonAsync<RequestCheckResponse>();

        Assert.Equal(37m, check!.Hours);
        Assert.Equal(138.528m - 37m, check.BalancesAfter.Single(b => b.Account == HolidayAccounts.Weeks1To5).Remaining);
        Assert.Empty(check.Errors);
        Assert.Empty(await MineAsync(employee)); // nothing is saved
    }

    [Fact]
    public async Task Employee_creates_and_withdraws_a_request()
    {
        var (employee, _) = await EmployeeAsync("r2@example.com");

        var created = await (await employee.PostAsJsonAsync("/api/requests", OneWeek)).Content.ReadFromJsonAsync<RequestResponse>();
        var withdraw = await employee.PostAsync($"/api/requests/{created!.Id}/withdraw", null);
        var again = await employee.PostAsync($"/api/requests/{created.Id}/withdraw", null);

        Assert.Equal(RequestStatuses.Pending, created.Status);
        Assert.Equal(37m, created.Hours);
        Assert.Equal(HttpStatusCode.NoContent, withdraw.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, again.StatusCode); // only pending requests can be changed
        Assert.Equal(RequestStatuses.Withdrawn, (await MineAsync(employee)).Single().Status);
    }

    [Fact]
    public async Task A_request_with_errors_is_not_created()
    {
        var (employee, _) = await EmployeeAsync("r3@example.com");

        var response = await employee.PostAsJsonAsync("/api/requests", OneWeek with { EndDate = new DateOnly(2026, 8, 1) });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(await MineAsync(employee));
    }

    [Fact]
    public async Task Pending_requests_count_against_the_balance()
    {
        var (employee, _) = await EmployeeAsync("r4@example.com");

        // 3 weeks (111 hours) leaves 27.528 hours, which is not enough for one more week.
        var threeWeeks = await employee.PostAsJsonAsync("/api/requests", OneWeek with { EndDate = new DateOnly(2026, 8, 21) });
        var oneMore = await employee.PostAsJsonAsync("/api/requests",
            OneWeek with { StartDate = new DateOnly(2026, 9, 7), EndDate = new DateOnly(2026, 9, 11) });

        Assert.Equal(HttpStatusCode.OK, threeWeeks.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, oneMore.StatusCode);
    }

    [Fact]
    public async Task The_same_day_cant_be_requested_twice()
    {
        var accounting = await LoginNewUserAsync("r14acc@example.com", Roles.Accounting);
        var (employee, _) = await EmployeeAsync("r14@example.com");
        var approved = await (await employee.PostAsJsonAsync("/api/requests", OneWeek)).Content.ReadFromJsonAsync<RequestResponse>();
        await accounting.PostAsJsonAsync($"/api/requests/{approved!.Id}/approve", new DecisionRequest(null));
        var pending = await employee.PostAsJsonAsync("/api/requests",
            OneWeek with { StartDate = new DateOnly(2026, 8, 17), EndDate = new DateOnly(2026, 8, 21) });

        // Friday 7 August is approved, Monday 17 August is pending. Week 6 doesn't help.
        var onApproved = await employee.PostAsJsonAsync("/api/requests",
            OneWeek with { StartDate = new DateOnly(2026, 8, 7), EndDate = new DateOnly(2026, 8, 10) });
        var onPending = await employee.PostAsJsonAsync("/api/requests",
            OneWeek with { Account = HolidayAccounts.Week6, StartDate = new DateOnly(2026, 8, 17), EndDate = new DateOnly(2026, 8, 17) });
        var between = await employee.PostAsJsonAsync("/api/requests",
            OneWeek with { StartDate = new DateOnly(2026, 8, 10), EndDate = new DateOnly(2026, 8, 14) });

        Assert.Equal(HttpStatusCode.OK, pending.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, onApproved.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, onPending.StatusCode);
        Assert.Equal(HttpStatusCode.OK, between.StatusCode);
    }

    [Fact]
    public async Task Withdrawn_days_can_be_requested_again()
    {
        var (employee, _) = await EmployeeAsync("r15@example.com");
        var first = await (await employee.PostAsJsonAsync("/api/requests", OneWeek)).Content.ReadFromJsonAsync<RequestResponse>();
        await employee.PostAsync($"/api/requests/{first!.Id}/withdraw", null);

        var again = await employee.PostAsJsonAsync("/api/requests", OneWeek);

        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
    }

    [Fact]
    public async Task Approving_takes_the_hours_from_the_balance()
    {
        var accounting = await LoginNewUserAsync("r5acc@example.com", Roles.Accounting);
        var (employee, id) = await EmployeeAsync("r5@example.com");
        var created = await (await employee.PostAsJsonAsync("/api/requests", OneWeek)).Content.ReadFromJsonAsync<RequestResponse>();

        var pending = await accounting.GetFromJsonAsync<List<RequestResponse>>("/api/requests/pending");
        var approve = await accounting.PostAsJsonAsync($"/api/requests/{created!.Id}/approve", new DecisionRequest("Have a nice trip"));
        var balances = await employee.GetFromJsonAsync<List<BalanceResponse>>($"/api/balances/{id}");

        Assert.Contains(pending!, r => r.Id == created.Id && r.Name == "Anna");
        Assert.Equal(HttpStatusCode.NoContent, approve.StatusCode);
        var weeks1To5 = balances!.Single(b => b.Account == HolidayAccounts.Weeks1To5);
        Assert.Equal(37m, weeks1To5.Used);
        Assert.Equal(138.528m - 37m, weeks1To5.Remaining);
        var mine = (await MineAsync(employee)).Single();
        Assert.Equal(RequestStatuses.Approved, mine.Status);
        Assert.Equal("Have a nice trip", mine.Comment);
    }

    [Fact]
    public async Task Admin_rejects_with_a_comment_and_the_balance_stays()
    {
        var admin = await factory.LoginAsAdminAsync();
        var (employee, id) = await EmployeeAsync("r6@example.com");
        var created = await (await employee.PostAsJsonAsync("/api/requests", OneWeek)).Content.ReadFromJsonAsync<RequestResponse>();

        var reject = await admin.PostAsJsonAsync($"/api/requests/{created!.Id}/reject", new DecisionRequest("Too busy in August"));
        var balances = await employee.GetFromJsonAsync<List<BalanceResponse>>($"/api/balances/{id}");

        Assert.Equal(HttpStatusCode.NoContent, reject.StatusCode);
        Assert.Equal(0m, balances!.Single(b => b.Account == HolidayAccounts.Weeks1To5).Used);
        var mine = (await MineAsync(employee)).Single();
        Assert.Equal(RequestStatuses.Rejected, mine.Status);
        Assert.Equal("Too busy in August", mine.Comment);
    }

    [Fact]
    public async Task Only_pending_requests_can_be_changed()
    {
        var accounting = await LoginNewUserAsync("r7acc@example.com", Roles.Accounting);
        var (employee, _) = await EmployeeAsync("r7@example.com");
        var created = await (await employee.PostAsJsonAsync("/api/requests", OneWeek)).Content.ReadFromJsonAsync<RequestResponse>();
        await accounting.PostAsJsonAsync($"/api/requests/{created!.Id}/approve", new DecisionRequest(null));

        var approveAgain = await accounting.PostAsJsonAsync($"/api/requests/{created.Id}/approve", new DecisionRequest(null));
        var reject = await accounting.PostAsJsonAsync($"/api/requests/{created.Id}/reject", new DecisionRequest(null));
        var withdraw = await employee.PostAsync($"/api/requests/{created.Id}/withdraw", null);

        Assert.Equal(HttpStatusCode.BadRequest, approveAgain.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, reject.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, withdraw.StatusCode);
    }

    [Fact]
    public async Task Nobody_approves_or_rejects_their_own_request()
    {
        // An accounting user who is also an employee.
        var (accounting, _) = await EmployeeAsync("r8acc@example.com", Roles.Accounting);
        var created = await (await accounting.PostAsJsonAsync("/api/requests", OneWeek)).Content.ReadFromJsonAsync<RequestResponse>();

        var approve = await accounting.PostAsJsonAsync($"/api/requests/{created!.Id}/approve", new DecisionRequest(null));
        var reject = await accounting.PostAsJsonAsync($"/api/requests/{created.Id}/reject", new DecisionRequest(null));

        Assert.Equal(HttpStatusCode.BadRequest, approve.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, reject.StatusCode);
    }

    [Fact]
    public async Task Employees_cant_decide_or_touch_other_requests()
    {
        var (employee, _) = await EmployeeAsync("r9@example.com");
        var (other, _) = await EmployeeAsync("r9b@example.com");
        var created = await (await other.PostAsJsonAsync("/api/requests", OneWeek)).Content.ReadFromJsonAsync<RequestResponse>();

        var pending = await employee.GetAsync("/api/requests/pending");
        var approve = await employee.PostAsJsonAsync($"/api/requests/{created!.Id}/approve", new DecisionRequest(null));
        var withdraw = await employee.PostAsync($"/api/requests/{created.Id}/withdraw", null);

        Assert.Equal(HttpStatusCode.Forbidden, pending.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, approve.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, withdraw.StatusCode);
    }

    [Fact]
    public async Task Overview_shows_pending_and_approved_requests_in_the_dates()
    {
        var accounting = await LoginNewUserAsync("r12acc@example.com", Roles.Accounting);
        var (employee, _) = await EmployeeAsync("r12@example.com");
        var approved = await (await employee.PostAsJsonAsync("/api/requests", OneWeek)).Content.ReadFromJsonAsync<RequestResponse>();
        await accounting.PostAsJsonAsync($"/api/requests/{approved!.Id}/approve", new DecisionRequest(null));
        var pending = await (await employee.PostAsJsonAsync("/api/requests",
            OneWeek with { StartDate = new DateOnly(2026, 8, 31), EndDate = new DateOnly(2026, 9, 4) })).Content.ReadFromJsonAsync<RequestResponse>();
        var withdrawn = await (await employee.PostAsJsonAsync("/api/requests",
            OneWeek with { StartDate = new DateOnly(2026, 8, 17), EndDate = new DateOnly(2026, 8, 17) })).Content.ReadFromJsonAsync<RequestResponse>();
        await employee.PostAsync($"/api/requests/{withdrawn!.Id}/withdraw", null);
        var september = await (await employee.PostAsJsonAsync("/api/requests",
            OneWeek with { StartDate = new DateOnly(2026, 9, 14), EndDate = new DateOnly(2026, 9, 14) })).Content.ReadFromJsonAsync<RequestResponse>();

        // August: the approved week and the pending week that starts on 31 August.
        var august = await accounting.GetFromJsonAsync<List<RequestResponse>>("/api/requests?from=2026-08-01&to=2026-08-31");

        Assert.Contains(august!, r => r.Id == approved.Id && r.Status == RequestStatuses.Approved);
        Assert.Contains(august!, r => r.Id == pending!.Id && r.Status == RequestStatuses.Pending);
        Assert.DoesNotContain(august!, r => r.Id == withdrawn.Id);
        Assert.DoesNotContain(august!, r => r.Id == september!.Id);
    }

    [Fact]
    public async Task Employees_cant_see_the_overview()
    {
        var (employee, _) = await EmployeeAsync("r13@example.com");

        var response = await employee.GetAsync("/api/requests?from=2026-08-01&to=2026-08-31");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Unknown_request_gives_404()
    {
        var (employee, _) = await EmployeeAsync("r10@example.com");

        var response = await employee.PostAsync($"/api/requests/{Guid.NewGuid()}/withdraw", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task User_without_employment_gives_404()
    {
        var user = await LoginNewUserAsync("r11@example.com", Roles.Employee);

        var check = await user.PostAsJsonAsync("/api/requests/check", OneWeek);
        var create = await user.PostAsJsonAsync("/api/requests", OneWeek);

        Assert.Equal(HttpStatusCode.NotFound, check.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, create.StatusCode);
    }

    private static async Task<List<RequestResponse>> MineAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<List<RequestResponse>>("/api/requests/mine"))!;

    // Creates a full-time employee who started on 1 January 2025, logs in as them and returns the id too.
    private async Task<(HttpClient Client, Guid Id)> EmployeeAsync(string email, string role = Roles.Employee)
    {
        var id = await IdOfAsync(email, role);
        var admin = await factory.LoginAsAdminAsync();
        await admin.PutAsJsonAsync($"/api/employees/{id}", new EmployeeRequest("Anna", new DateOnly(2025, 1, 1), null));
        return (await factory.LoginAsync(email, "secret123"), id);
    }

    // Creates a user with the password "secret123" and logs in as them.
    private async Task<HttpClient> LoginNewUserAsync(string email, string role)
    {
        await IdOfAsync(email, role);
        return await factory.LoginAsync(email, "secret123");
    }

    // Creates the user and returns the id.
    private async Task<Guid> IdOfAsync(string email, string role)
    {
        var admin = await factory.LoginAsAdminAsync();
        await admin.PostAsJsonAsync("/api/users", new CreateUserRequest(email, "secret123", role));
        var users = await admin.GetFromJsonAsync<List<UserResponse>>("/api/users");
        return users!.Single(u => u.Email == email).Id;
    }
}
