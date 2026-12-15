using Data;

namespace Business;

// Holiday earned in one month, in hours, for each account.
public record EarnedHoliday(decimal Weeks1To5, decimal Week6);

// How much holiday an employee earns (docs/case.md).
// Each day employed earns its share of the month: part of the month, part time and
// changes in schedule or rules all work out by themselves.
public static class HolidayCalculator
{
    public const decimal FullTimeWeekHours = 37m;

    public static EarnedHoliday ForMonth(int year, int month, Employee employee, List<WorkSchedule> schedules, List<Rule> rules)
    {
        var daysInMonth = DateTime.DaysInMonth(year, month);
        decimal weeks1To5 = 0;
        decimal week6 = 0;

        for (var day = 1; day <= daysInMonth; day++)
        {
            var date = new DateOnly(year, month, day);
            var employed = date >= employee.StartDate && (employee.EndDate is null || date <= employee.EndDate);
            if (!employed)
                continue;

            var weekHours = WeekHours(ScheduleOn(date, schedules));

            // Weeks 1–5 are earned in days. A holiday day is a fifth of the week (7.4 hours full time).
            var days = RuleService.ValueOn(rules, RuleNames.DaysEarnedPerMonth, date);
            weeks1To5 += days * weekHours / 5 / daysInMonth;

            // The week 6 rule is in full-time hours. Part time earns a proportional share.
            var hours = RuleService.ValueOn(rules, RuleNames.Week6HoursEarnedPerMonth, date);
            week6 += hours * weekHours / FullTimeWeekHours / daysInMonth;
        }

        // Rounding to 4 decimals removes tiny leftovers from the division.
        return new EarnedHoliday(Math.Round(weeks1To5, 4), Math.Round(week6, 4));
    }

    // The schedule on a date: the latest one that has started.
    // Days before the first schedule use the first schedule.
    public static WorkSchedule ScheduleOn(DateOnly date, List<WorkSchedule> schedules)
    {
        var sorted = schedules.OrderBy(s => s.StartDate).ToList();
        return sorted.LastOrDefault(s => s.StartDate <= date)
            ?? sorted.FirstOrDefault()
            ?? throw new InvalidOperationException("The employee has no work schedule");
    }

    // The hours of one work week, Monday to Friday.
    public static decimal WeekHours(WorkSchedule s) =>
        s.Monday + s.Tuesday + s.Wednesday + s.Thursday + s.Friday;
}
