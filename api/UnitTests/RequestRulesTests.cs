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

    private static RequestCheck Check(DateOnly from, DateOnly to, List<Balance>? balances = null, List<DateOnly>? daysOff = null) =>
        RequestRules.Check(HolidayAccounts.Weeks1To5, from, to, FullTime, daysOff ?? [], balances ?? Plenty, Today);

    [Fact]
    public void Each_day_costs_the_hours_of_the_schedule()
    {
        // Act: Monday 1 March to Friday 5 March 2027.
        var check = Check(new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 5));

        // Assert
        Assert.Equal(37m, check.Hours);
        Assert.Empty(check.Errors);
        Assert.Empty(check.Warnings);
    }

    [Fact]
    public void Weekends_and_days_off_cost_nothing()
    {
        // Act: Monday to Sunday, with Wednesday as a company day off.
        var check = Check(new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 7), daysOff: [new DateOnly(2027, 3, 3)]);

        // Assert
        Assert.Equal(29.5m, check.Hours);
    }

    [Fact]
    public void The_oldest_holiday_year_is_used_first()
    {
        // Arrange
        List<Balance> balances = [Weeks1To5(new DateOnly(2025, 9, 1), 10), Weeks1To5(new DateOnly(2026, 9, 1), 100)];

        // Act: Monday and Tuesday: 15 hours. 10 from the old year, 5 from the new one.
        var check = Check(new DateOnly(2026, 12, 14), new DateOnly(2026, 12, 15), balances);

        // Assert
        Assert.Equal([new HoursTaken(new DateOnly(2025, 9, 1), 10), new HoursTaken(new DateOnly(2026, 9, 1), 5)], check.Taken);
        Assert.Empty(check.Errors);
    }

    [Fact]
    public void Error_when_there_is_not_enough_holiday_left()
    {
        // Act
        var check = Check(new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 5), [Weeks1To5(new DateOnly(2026, 9, 1), 10)]);

        // Assert
        Assert.Single(check.Errors);
    }

    [Fact]
    public void Warning_when_other_holiday_is_less_than_1_month_ahead()
    {
        // Act
        var check = Check(new DateOnly(2026, 12, 21), new DateOnly(2026, 12, 21));

        // Assert
        Assert.Single(check.Warnings);
    }

    // Weeks 1–5 holiday that can be used from the period start until it expires.
    private static Balance Weeks1To5(DateOnly periodStart, decimal remaining) => new(
        HolidayAccounts.Weeks1To5, periodStart, periodStart, HolidayPeriods.Weeks1To5Expires(periodStart), remaining, 0, remaining);
}
