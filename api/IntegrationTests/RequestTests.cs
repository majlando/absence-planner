using System.Net;
using System.Net.Http.Json;
using Business;
using Data;
using LinqToDB;

namespace IntegrationTests;

// Holiday requests, cancellations and transfers through the API.
// Today is 15 June 2026 in these tests (FixedDateApiFactory).
// The employees start on 1 January 2025, full time: 138.528 hours of weeks 1–5 holiday (September–May).
public class RequestTests(FixedDateApiFactory factory) : IClassFixture<FixedDateApiFactory>
{
    // Monday 3 August to Friday 7 August 2026: 37 hours.
    private static readonly NewRequest OneWeek =
        new(HolidayAccounts.Weeks1To5, new DateOnly(2026, 8, 3), new DateOnly(2026, 8, 7));

    private static readonly DateOnly Start = new(2025, 1, 1);

    [Fact]
    public async Task The_same_day_cant_be_requested_twice()
    {
        // Arrange
        var (employee, _) = await factory.LoginNewEmployeeAsync("r14@example.com", Start);
        await employee.PostAsJsonAsync("/api/requests", OneWeek);

        // Act: Friday 7 August is already in the first request.
        var response = await employee.PostAsJsonAsync("/api/requests",
            OneWeek with { StartDate = new DateOnly(2026, 8, 7), EndDate = new DateOnly(2026, 8, 10) });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Approving_takes_the_hours_from_the_balance()
    {
        // Arrange
        var accounting = await factory.LoginNewUserAsync("r5acc@example.com", Roles.Accounting);
        var (employee, id) = await factory.LoginNewEmployeeAsync("r5@example.com", Start);
        var created = await (await employee.PostAsJsonAsync("/api/requests", OneWeek)).Content.ReadFromJsonAsync<RequestResponse>();

        // Act
        var pending = await accounting.GetFromJsonAsync<List<RequestResponse>>("/api/requests/pending");
        var approve = await accounting.PostAsJsonAsync($"/api/requests/{created!.Id}/approve", new DecisionRequest("Have a nice trip"));
        var balances = await employee.GetFromJsonAsync<List<BalanceResponse>>($"/api/balances/{id}");

        // Assert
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
    public async Task Cancelling_approved_holiday_gives_the_hours_back()
    {
        // Arrange: An approved week in August.
        var accounting = await factory.LoginNewUserAsync("r16acc@example.com", Roles.Accounting);
        var (employee, id) = await factory.LoginNewEmployeeAsync("r16@example.com", Start);
        var created = await (await employee.PostAsJsonAsync("/api/requests", OneWeek)).Content.ReadFromJsonAsync<RequestResponse>();
        await accounting.PostAsJsonAsync($"/api/requests/{created!.Id}/approve", new DecisionRequest(null));

        // Act: The employee asks to cancel it, and accounting approves the cancellation.
        var cancel = await employee.PostAsync($"/api/requests/{created.Id}/cancel", null);
        var pending = await accounting.GetFromJsonAsync<List<RequestResponse>>("/api/requests/pending");
        var approve = await accounting.PostAsJsonAsync($"/api/requests/{created.Id}/approve", new DecisionRequest(null));
        var balances = await employee.GetFromJsonAsync<List<BalanceResponse>>($"/api/balances/{id}");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, cancel.StatusCode);
        Assert.Contains(pending!, r => r.Id == created.Id && r.Status == RequestStatuses.CancelRequested);
        Assert.Equal(HttpStatusCode.NoContent, approve.StatusCode);
        var weeks1To5 = balances!.Single(b => b.Account == HolidayAccounts.Weeks1To5);
        Assert.Equal(0m, weeks1To5.Used);
        Assert.Equal(138.528m, weeks1To5.Remaining);
        Assert.Equal(RequestStatuses.Cancelled, (await MineAsync(employee)).Single().Status);
    }

    [Fact]
    public async Task Transferring_the_5th_week_moves_the_hours_to_the_next_holiday_year()
    {
        // Arrange: 138.528 hours in the holiday year from 1 September 2025. A full-time week is 37 hours.
        var accounting = await factory.LoginNewUserAsync("r17acc@example.com", Roles.Accounting);
        var (employee, id) = await factory.LoginNewEmployeeAsync("r17@example.com", Start);
        var thisYear = new DateOnly(2025, 9, 1);

        // Act
        var tooMuch = await employee.PostAsJsonAsync("/api/transfers", new NewTransfer(thisYear, 40));
        var asked = await employee.PostAsJsonAsync("/api/transfers", new NewTransfer(thisYear, 30));
        var pending = await accounting.GetFromJsonAsync<List<TransferResponse>>("/api/transfers/pending");
        var transfer = pending!.Single(t => t.UserId == id);
        var approve = await accounting.PostAsJsonAsync($"/api/transfers/{transfer.Id}/approve", new DecisionRequest(null));
        var balances = await employee.GetFromJsonAsync<List<BalanceResponse>>($"/api/balances/{id}");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, tooMuch.StatusCode); // more than 1 week
        Assert.Equal(HttpStatusCode.NoContent, asked.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, approve.StatusCode);
        var weeks1To5 = balances!.Where(b => b.Account == HolidayAccounts.Weeks1To5).ToList();
        Assert.Equal(138.528m - 30m, weeks1To5.Single(b => b.PeriodStart == thisYear).Remaining);
        Assert.Equal(30m, weeks1To5.Single(b => b.PeriodStart == thisYear.AddYears(1)).Remaining);
    }

    [Fact]
    public async Task The_overview_lists_everyone_employed_in_the_month()
    {
        // Arrange: One employee without holiday, and one who left before August.
        var (employee, id) = await factory.LoginNewEmployeeAsync("r18@example.com", Start);
        var leftId = await factory.RegisterEmployeeAsync("r18left@example.com", Start, new DateOnly(2026, 6, 30));

        // Act
        var people = await employee.GetFromJsonAsync<List<OverviewPerson>>("/api/requests/people?from=2026-08-01&to=2026-08-31");

        // Assert
        Assert.Contains(people!, p => p.UserId == id);
        Assert.DoesNotContain(people!, p => p.UserId == leftId);
    }

    [Fact]
    public async Task Overlapping_requests_cant_both_be_approved()
    {
        // Arrange: a double-click on "Send request" can save the same request twice, if both arrive at once.
        // The copy is inserted straight into the database, because the API refuses a second request sent afterwards.
        var accounting = await factory.LoginNewUserAsync("r15acc@example.com", Roles.Accounting);
        var (employee, _) = await factory.LoginNewEmployeeAsync("r15@example.com", Start);
        var first = await (await employee.PostAsJsonAsync("/api/requests", OneWeek)).Content.ReadFromJsonAsync<RequestResponse>();
        var copy = new HolidayRequest
        {
            Id = Guid.NewGuid(),
            UserId = first!.UserId,
            Account = first.Account,
            StartDate = first.StartDate,
            EndDate = first.EndDate,
            Hours = first.Hours,
            Status = RequestStatuses.Pending,
        };
        await using (var db = new AppDataConnection(factory.ConnectionString))
            await db.InsertAsync(copy);

        // Act
        var approveFirst = await accounting.PostAsJsonAsync($"/api/requests/{first.Id}/approve", new DecisionRequest(null));
        var approveCopy = await accounting.PostAsJsonAsync($"/api/requests/{copy.Id}/approve", new DecisionRequest(null));

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, approveFirst.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, approveCopy.StatusCode);
    }

    [Fact]
    public async Task Nobody_approves_or_rejects_their_own_request()
    {
        // Arrange: An accounting user who is also an employee.
        var (accounting, _) = await factory.LoginNewEmployeeAsync("r8acc@example.com", Start, Roles.Accounting);
        var created = await (await accounting.PostAsJsonAsync("/api/requests", OneWeek)).Content.ReadFromJsonAsync<RequestResponse>();

        // Act
        var approve = await accounting.PostAsJsonAsync($"/api/requests/{created!.Id}/approve", new DecisionRequest(null));
        var reject = await accounting.PostAsJsonAsync($"/api/requests/{created.Id}/reject", new DecisionRequest(null));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, approve.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, reject.StatusCode);
    }

    private static async Task<List<RequestResponse>> MineAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<List<RequestResponse>>("/api/requests/mine"))!;
}
