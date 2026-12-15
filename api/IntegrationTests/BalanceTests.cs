using System.Net;
using System.Net.Http.Json;
using Business;

namespace IntegrationTests;

// Holiday balances through the API.
// Today is 15 June 2026 in these tests (FixedDateApiFactory).
public class BalanceTests(FixedDateApiFactory factory) : IClassFixture<FixedDateApiFactory>
{
    [Fact]
    public async Task Earned_holiday_is_added_for_each_finished_month()
    {
        // Arrange
        var accounting = await factory.LoginNewUserAsync("acc1@example.com", Roles.Accounting);
        var id = await factory.RegisterEmployeeAsync("emp1@example.com", new DateOnly(2025, 1, 1), new DateOnly(2025, 12, 31));

        // Act
        var balances = await accounting.GetFromJsonAsync<List<BalanceResponse>>($"/api/balances/{id}");

        // Assert: Weeks 1–5 from Jan–Aug 2025 expired on 31 Dec 2025, so they are not shown.
        Assert.Collection(balances!,
            b =>
            {
                Assert.Equal(HolidayAccounts.Weeks1To5, b.Account);
                Assert.Equal(new DateOnly(2025, 9, 1), b.PeriodStart);
                Assert.Equal(new DateOnly(2026, 12, 31), b.Expires);
                Assert.Equal(4 * 15.392m, b.Remaining); // September–December, 2.08 days × 7.4 hours a month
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
        var accounting = await factory.LoginNewUserAsync("acc9@example.com", Roles.Accounting);
        var id = await factory.RegisterEmployeeAsync("emp9@example.com", new DateOnly(2026, 4, 1), null);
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
        var accounting = await factory.LoginNewUserAsync("acc4@example.com", Roles.Accounting);
        var id = await factory.RegisterEmployeeAsync("emp4@example.com", new DateOnly(2026, 5, 1), null);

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

    [Fact]
    public async Task An_entry_outside_the_supported_years_gives_400()
    {
        // Arrange
        var accounting = await factory.LoginNewUserAsync("acc5@example.com", Roles.Accounting);
        var id = await factory.RegisterEmployeeAsync("emp5@example.com", new DateOnly(2026, 5, 1));

        // Act: 1 January in year 1, which is also what a request without a date gets.
        var response = await accounting.PostAsJsonAsync($"/api/balances/{id}/entries",
            new EntryRequest(HolidayAccounts.Weeks1To5, EntryTypes.Opening, new DateOnly(1, 1, 1), 20));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
