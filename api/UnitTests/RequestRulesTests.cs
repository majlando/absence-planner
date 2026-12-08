using Business;
using Data;

namespace UnitTests;

public class RequestRulesTests
{
    // Monday–Thursday 7.5 hours, Friday 7 hours: 37 hours.
    private static readonly List<WorkSchedule> FullTime = [EmployeeService.DefaultSchedule(Guid.Empty, new DateOnly(2020, 1, 1))];

    private static readonly DateOnly Today = new(2026, 12, 1);

    // Plenty of weeks 1–5 holiday, earned from 1 September 2026 and usable until 31 December 2027.
    private static readonly List<Balance> Plenty = [Weeks1To5(new DateOnly(2026, 9, 1), 200)];

    private static RequestCheck Check(DateOnly from, DateOnly to, List<Balance>? balances = null,
        List<DateOnly>? daysOff = null, DateOnly? today = null, string account = HolidayAccounts.Weeks1To5) =>
        RequestRules.Check(account, from, to, FullTime, daysOff ?? [], balances ?? Plenty, today ?? Today);

    [Fact]
    public void Each_day_costs_the_hours_of_the_schedule()
    {
        // Monday 1 March to Friday 5 March 2027.
        var check = Check(new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 5));

        Assert.Equal(37m, check.Hours);
        Assert.Empty(check.Errors);
        Assert.Empty(check.Warnings);
    }

    [Fact]
    public void Weekends_and_days_off_cost_nothing()
    {
        // Monday to Sunday, with Wednesday as a company day off.
        var check = Check(new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 7), daysOff: [new DateOnly(2027, 3, 3)]);

        Assert.Equal(29.5m, check.Hours);
    }

    [Fact]
    public void Weekends_cost_nothing_even_for_weekend_workers()
    {
        List<WorkSchedule> weekends = [new() { StartDate = new DateOnly(2020, 1, 1), Saturday = 8, Sunday = 8 }];

        // Saturday and Sunday.
        var check = RequestRules.Check(HolidayAccounts.Weeks1To5, new DateOnly(2027, 3, 6), new DateOnly(2027, 3, 7),
            weekends, [], Plenty, Today);

        Assert.Equal(0m, check.Hours);
    }

    [Fact]
    public void The_oldest_holiday_year_is_used_first()
    {
        List<Balance> balances = [Weeks1To5(new DateOnly(2025, 9, 1), 10), Weeks1To5(new DateOnly(2026, 9, 1), 100)];

        // Monday and Tuesday: 15 hours. 10 from the old year, 5 from the new one.
        var check = Check(new DateOnly(2026, 12, 14), new DateOnly(2026, 12, 15), balances);

        Assert.Equal([new HoursTaken(new DateOnly(2025, 9, 1), 10), new HoursTaken(new DateOnly(2026, 9, 1), 5)], check.Taken);
        Assert.Empty(check.Errors);
    }

    [Fact]
    public void Holiday_is_not_used_after_it_expires()
    {
        // The 2025 year expires on 31 December 2026, so a day in January 2027 uses the 2026 year.
        List<Balance> balances = [Weeks1To5(new DateOnly(2025, 9, 1), 100), Weeks1To5(new DateOnly(2026, 9, 1), 100)];

        var check = Check(new DateOnly(2027, 1, 4), new DateOnly(2027, 1, 4), balances);

        Assert.Equal([new HoursTaken(new DateOnly(2026, 9, 1), 7.5m)], check.Taken);
    }

    [Fact]
    public void Error_when_there_is_not_enough_holiday_left()
    {
        var check = Check(new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 5), [Weeks1To5(new DateOnly(2026, 9, 1), 10)]);

        Assert.Single(check.Errors);
    }

    [Fact]
    public void Error_when_the_holiday_cant_be_used_yet()
    {
        // Week 6 earned in 2026 can first be used from 1 May 2027.
        List<Balance> balances = [Balance(HolidayAccounts.Week6, new DateOnly(2026, 1, 1), 37)];

        var check = Check(new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 1), balances, account: HolidayAccounts.Week6);

        Assert.Single(check.Errors);
    }

    [Fact]
    public void Only_the_chosen_account_is_used()
    {
        // Plenty of weeks 1–5, but no week 6.
        var check = Check(new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 1), account: HolidayAccounts.Week6);

        Assert.Single(check.Errors);
    }

    [Fact]
    public void Error_when_the_end_date_is_before_the_start_date()
    {
        var check = Check(new DateOnly(2027, 3, 5), new DateOnly(2027, 3, 1));

        Assert.Single(check.Errors);
    }

    [Fact]
    public void Error_when_the_request_is_longer_than_1_year()
    {
        var check = Check(new DateOnly(2027, 3, 1), new DateOnly(2028, 3, 2));

        Assert.Equal(["A request can be at most 1 year long"], check.Errors);
    }

    [Fact]
    public void Error_when_the_dates_are_outside_2000_to_2100()
    {
        var check = Check(new DateOnly(1999, 12, 31), new DateOnly(2000, 1, 3));
        var farAway = Check(new DateOnly(9999, 12, 1), new DateOnly(9999, 12, 31));

        Assert.Equal([CalendarService.YearError], check.Errors);
        Assert.Equal([CalendarService.YearError], farAway.Errors);
    }

    [Fact]
    public void Error_when_the_request_costs_nothing()
    {
        // Saturday and Sunday.
        var check = Check(new DateOnly(2027, 3, 6), new DateOnly(2027, 3, 7));

        Assert.Single(check.Errors);
    }

    [Fact]
    public void Warning_when_other_holiday_is_less_than_1_month_ahead()
    {
        var check = Check(new DateOnly(2026, 12, 21), new DateOnly(2026, 12, 21));

        Assert.Single(check.Warnings);
    }

    [Fact]
    public void No_warning_when_other_holiday_is_1_month_ahead()
    {
        var check = Check(new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 1));

        Assert.Empty(check.Warnings);
    }

    // 15 working days: Monday 28 June to Friday 16 July 2027.
    private static readonly DateOnly SummerFrom = new(2027, 6, 28);
    private static readonly DateOnly SummerTo = new(2027, 7, 16);

    [Fact]
    public void Warning_when_summer_holiday_is_less_than_3_months_ahead()
    {
        var check = Check(SummerFrom, SummerTo, today: new DateOnly(2027, 5, 1));

        Assert.Single(check.Warnings);
    }

    [Fact]
    public void No_warning_when_summer_holiday_is_3_months_ahead()
    {
        var check = Check(SummerFrom, SummerTo, today: new DateOnly(2027, 3, 28));

        Assert.Empty(check.Warnings);
    }

    [Fact]
    public void Two_weeks_in_summer_only_need_1_month()
    {
        // 10 working days.
        var check = Check(SummerFrom, new DateOnly(2027, 7, 9), today: new DateOnly(2027, 5, 1));

        Assert.Empty(check.Warnings);
    }

    private static Balance Weeks1To5(DateOnly periodStart, decimal remaining) =>
        Balance(HolidayAccounts.Weeks1To5, periodStart, remaining);

    private static Balance Balance(string account, DateOnly periodStart, decimal remaining) => new(
        account, periodStart, HolidayPeriods.UsableFrom(account, periodStart), HolidayPeriods.Expires(account, periodStart),
        remaining, 0, remaining);
}
