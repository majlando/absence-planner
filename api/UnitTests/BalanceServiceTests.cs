using Business;
using Data;

namespace UnitTests;

// The earned-holiday calculation and the balance summary.
public class BalanceServiceTests
{
    // The earning rules started on 1 September 2020 (the new Holiday Act).
    private static readonly List<Rule> Rules =
    [
        new() { Name = RuleNames.DaysEarnedPerMonth, Value = 2.08m, StartDate = new DateOnly(2020, 9, 1) },
        new() { Name = RuleNames.Week6HoursEarnedPerMonth, Value = 3.083m, StartDate = new DateOnly(2020, 9, 1) },
    ];

    private static Employee Anna(DateOnly start, DateOnly? end = null) => new() { Name = "Anna", StartDate = start, EndDate = end };

    [Fact]
    public void Finished_months_are_from_the_start_month_to_last_month()
    {
        // Act
        var months = BalanceService.FinishedMonths(Anna(new DateOnly(2026, 3, 15)), Rules, new DateOnly(2026, 6, 15));

        // Assert
        Assert.Equal([new DateOnly(2026, 3, 1), new DateOnly(2026, 4, 1), new DateOnly(2026, 5, 1)], months);
    }

    [Fact]
    public void Summarize_adds_up_each_holiday_year()
    {
        // Arrange
        List<HolidayEntry> entries =
        [
            Entry(HolidayAccounts.Weeks1To5, new DateOnly(2025, 9, 1), EntryTypes.Opening, 20),
            Entry(HolidayAccounts.Weeks1To5, new DateOnly(2025, 9, 1), EntryTypes.Earned, 15.392m),
            Entry(HolidayAccounts.Weeks1To5, new DateOnly(2025, 9, 1), EntryTypes.Used, -7.4m),
            Entry(HolidayAccounts.Week6, new DateOnly(2025, 1, 1), EntryTypes.Earned, 3.083m),
        ];

        // Act
        var balances = BalanceService.Summarize(entries, new DateOnly(2026, 6, 15));

        // Assert
        Assert.Equal(2, balances.Count);
        var weeks1To5 = balances[0];
        Assert.Equal(HolidayAccounts.Weeks1To5, weeks1To5.Account);
        Assert.Equal(35.392m, weeks1To5.Earned);
        Assert.Equal(7.4m, weeks1To5.Used);
        Assert.Equal(27.992m, weeks1To5.Remaining);
        Assert.Equal(new DateOnly(2026, 12, 31), weeks1To5.Expires);
        Assert.Equal(new DateOnly(2026, 5, 1), balances[1].UsableFrom);
    }

    private static HolidayEntry Entry(string account, DateOnly periodStart, string type, decimal hours) => new()
    {
        Account = account, PeriodStart = periodStart, Date = periodStart, Type = type, Hours = hours,
    };
}
