using Business;
using Data;

namespace UnitTests;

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
        var months = BalanceService.FinishedMonths(Anna(new DateOnly(2026, 3, 15)), Rules, new DateOnly(2026, 6, 15));

        Assert.Equal([new DateOnly(2026, 3, 1), new DateOnly(2026, 4, 1), new DateOnly(2026, 5, 1)], months);
    }

    [Fact]
    public void Last_month_is_finished_on_the_first()
    {
        var months = BalanceService.FinishedMonths(Anna(new DateOnly(2026, 5, 1)), Rules, new DateOnly(2026, 6, 1));

        Assert.Equal([new DateOnly(2026, 5, 1)], months);
    }

    [Fact]
    public void No_months_after_the_end_date()
    {
        var months = BalanceService.FinishedMonths(
            Anna(new DateOnly(2026, 1, 1), new DateOnly(2026, 2, 10)), Rules, new DateOnly(2026, 6, 15));

        Assert.Equal([new DateOnly(2026, 1, 1), new DateOnly(2026, 2, 1)], months);
    }

    [Fact]
    public void No_months_before_the_rules_started()
    {
        var months = BalanceService.FinishedMonths(Anna(new DateOnly(2019, 3, 1)), Rules, new DateOnly(2020, 11, 1));

        Assert.Equal([new DateOnly(2020, 9, 1), new DateOnly(2020, 10, 1)], months);
    }

    [Fact]
    public void Summarize_adds_up_each_holiday_year()
    {
        List<HolidayEntry> entries =
        [
            Entry(HolidayAccounts.Weeks1To5, new DateOnly(2025, 9, 1), EntryTypes.Opening, 20),
            Entry(HolidayAccounts.Weeks1To5, new DateOnly(2025, 9, 1), EntryTypes.Earned, 15.392m),
            Entry(HolidayAccounts.Weeks1To5, new DateOnly(2025, 9, 1), EntryTypes.Used, -7.4m),
            Entry(HolidayAccounts.Week6, new DateOnly(2025, 1, 1), EntryTypes.Earned, 3.083m),
        ];

        var balances = BalanceService.Summarize(entries, new DateOnly(2026, 6, 15));

        Assert.Equal(2, balances.Count);
        var weeks1To5 = balances[0];
        Assert.Equal(HolidayAccounts.Weeks1To5, weeks1To5.Account);
        Assert.Equal(35.392m, weeks1To5.Earned);
        Assert.Equal(7.4m, weeks1To5.Used);
        Assert.Equal(27.992m, weeks1To5.Remaining);
        Assert.Equal(new DateOnly(2026, 12, 31), weeks1To5.Expires);
        Assert.Equal(new DateOnly(2026, 5, 1), balances[1].UsableFrom);
    }

    [Fact]
    public void Summarize_leaves_out_expired_holiday_years()
    {
        List<HolidayEntry> entries = [Entry(HolidayAccounts.Weeks1To5, new DateOnly(2024, 9, 1), EntryTypes.Earned, 15.392m)];

        Assert.Empty(BalanceService.Summarize(entries, new DateOnly(2026, 1, 1)));
    }

    private static HolidayEntry Entry(string account, DateOnly periodStart, string type, decimal hours) => new()
    {
        Account = account, PeriodStart = periodStart, Date = periodStart, Type = type, Hours = hours,
    };
}
