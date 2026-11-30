using Business;
using Data;

namespace UnitTests;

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

    [Fact]
    public void Full_time_full_month()
    {
        var earned = HolidayCalculator.ForMonth(2025, 3, Anna(Jan1), [FullTime(Jan1)], Rules);

        Assert.Equal(15.392m, earned.Weeks1To5); // 2.08 days × 7.4 hours
        Assert.Equal(3.083m, earned.Week6);
    }

    // 2.08 days × 12 = 24.96 days, which the law calls 25 days. The same for 3.083 × 12 = 36.996 hours.
    [Fact]
    public void Full_time_full_year_is_about_185_and_37_hours()
    {
        var anna = Anna(new DateOnly(2024, 1, 1));
        List<WorkSchedule> schedules = [FullTime(anna.StartDate)];

        // Weeks 1–5: September 2025 to August 2026. Week 6: January to December 2025.
        var weeks1To5 = Enumerable.Range(0, 12)
            .Select(i => new DateOnly(2025, 9, 1).AddMonths(i))
            .Sum(month => HolidayCalculator.ForMonth(month.Year, month.Month, anna, schedules, Rules).Weeks1To5);
        var week6 = Enumerable.Range(1, 12)
            .Sum(month => HolidayCalculator.ForMonth(2025, month, anna, schedules, Rules).Week6);

        Assert.Equal(184.704m, weeks1To5);
        Assert.Equal(36.996m, week6);
    }

    [Fact]
    public void Part_time_earns_its_share()
    {
        var earned = HolidayCalculator.ForMonth(2025, 3, Anna(Jan1), [PartTime(Jan1)], Rules);

        Assert.Equal(12.48m, earned.Weeks1To5); // 2.08 days × 6 hours
        Assert.Equal(Math.Round(3.083m * 30 / 37, 4), earned.Week6);
    }

    [Fact]
    public void Starting_on_the_15th_earns_for_17_of_31_days()
    {
        var start = new DateOnly(2025, 1, 15);

        var earned = HolidayCalculator.ForMonth(2025, 1, Anna(start), [FullTime(start)], Rules);

        Assert.Equal(Math.Round(15.392m * 17 / 31, 4), earned.Weeks1To5);
        Assert.Equal(Math.Round(3.083m * 17 / 31, 4), earned.Week6);
    }

    [Fact]
    public void Leaving_on_the_10th_earns_for_10_of_31_days()
    {
        var earned = HolidayCalculator.ForMonth(2025, 3, Anna(Jan1, new DateOnly(2025, 3, 10)), [FullTime(Jan1)], Rules);

        Assert.Equal(Math.Round(15.392m * 10 / 31, 4), earned.Weeks1To5);
    }

    [Fact]
    public void Not_employed_earns_nothing()
    {
        var start = new DateOnly(2025, 4, 1);

        var earned = HolidayCalculator.ForMonth(2025, 3, Anna(start), [FullTime(start)], Rules);

        Assert.Equal(0m, earned.Weeks1To5);
        Assert.Equal(0m, earned.Week6);
    }

    [Fact]
    public void A_new_schedule_counts_from_its_start_date()
    {
        // Full time 1–15 January, part time from 16 January.
        List<WorkSchedule> schedules = [FullTime(Jan1), PartTime(new DateOnly(2025, 1, 16))];

        var earned = HolidayCalculator.ForMonth(2025, 1, Anna(Jan1), schedules, Rules);

        Assert.Equal(Math.Round(15.392m * 15 / 31 + 12.48m * 16 / 31, 4), earned.Weeks1To5);
    }

    [Fact]
    public void Days_before_the_first_schedule_use_the_first_schedule()
    {
        // The start date was moved back to 1 January, but the schedule still starts 1 February.
        var earned = HolidayCalculator.ForMonth(2025, 1, Anna(Jan1), [FullTime(new DateOnly(2025, 2, 1))], Rules);

        Assert.Equal(15.392m, earned.Weeks1To5);
    }
}
