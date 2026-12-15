using Business;
using Data;

namespace UnitTests;

// How much holiday an employee earns in a month: full time, part time, mid-month start.
public class HolidayCalculatorTests
{
    // The Business Esbjerg rules: 2.08 days and 3.083 week-6 hours per month.
    private static readonly List<Rule> Rules =
    [
        new() { Name = RuleNames.DaysEarnedPerMonth, Value = 2.08m, StartDate = new DateOnly(2020, 9, 1) },
        new() { Name = RuleNames.Week6HoursEarnedPerMonth, Value = 3.083m, StartDate = new DateOnly(2020, 9, 1) },
    ];

    // Monday–Thursday 7.5 hours, Friday 7 hours: 37 hours.
    private static WorkSchedule FullTime(DateOnly start) => EmployeeService.DefaultSchedule(Guid.Empty, start);

    // Monday–Thursday 7.5 hours: 30 hours.
    private static WorkSchedule PartTime(DateOnly start) => new()
    {
        StartDate = start, Monday = 7.5m, Tuesday = 7.5m, Wednesday = 7.5m, Thursday = 7.5m,
    };

    private static Employee Anna(DateOnly start, DateOnly? end = null) => new() { Name = "Anna", StartDate = start, EndDate = end };

    private static readonly DateOnly Jan1 = new(2025, 1, 1);

    // 2.08 days × 12 = 24.96 days, which the law calls 25 days. Likewise, 3.083 × 12 = 36.996 hours counts as 37.
    [Fact]
    public void Full_time_full_year_is_about_185_and_37_hours()
    {
        // Arrange
        var anna = Anna(new DateOnly(2024, 1, 1));
        List<WorkSchedule> schedules = [FullTime(anna.StartDate)];

        // Act: add up 12 months (weeks 1–5: Sep 2025 – Aug 2026, week 6: Jan – Dec 2025)
        var weeks1To5 = Enumerable.Range(0, 12)
            .Select(i => new DateOnly(2025, 9, 1).AddMonths(i))
            .Sum(month => HolidayCalculator.ForMonth(month.Year, month.Month, anna, schedules, Rules).Weeks1To5);
        var week6 = Enumerable.Range(1, 12)
            .Sum(month => HolidayCalculator.ForMonth(2025, month, anna, schedules, Rules).Week6);

        // Assert
        Assert.Equal(184.704m, weeks1To5);
        Assert.Equal(36.996m, week6);
    }

    [Fact]
    public void Part_time_earns_its_share()
    {
        // Act
        var earned = HolidayCalculator.ForMonth(2025, 3, Anna(Jan1), [PartTime(Jan1)], Rules);

        // Assert
        Assert.Equal(12.48m, earned.Weeks1To5); // 2.08 days × 6 hours
        Assert.Equal(Math.Round(3.083m * 30 / 37, 4), earned.Week6);
    }

    [Fact]
    public void Starting_on_the_15th_earns_for_17_of_31_days()
    {
        // Arrange
        var start = new DateOnly(2025, 1, 15);

        // Act
        var earned = HolidayCalculator.ForMonth(2025, 1, Anna(start), [FullTime(start)], Rules);

        // Assert
        Assert.Equal(Math.Round(15.392m * 17 / 31, 4), earned.Weeks1To5);
        Assert.Equal(Math.Round(3.083m * 17 / 31, 4), earned.Week6);
    }
}
