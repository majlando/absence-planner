using Data;

namespace Business;

// Hours taken from one holiday year.
public record HoursTaken(DateOnly PeriodStart, decimal Hours);

// The result of checking a holiday request. Errors stop the request, warnings don't.
public record RequestCheck(decimal Hours, List<HoursTaken> Taken, List<string> Errors, List<string> Warnings);

// The rules for a holiday request (docs/case.md): whole days from one account.
public static class RequestRules
{
    public static RequestCheck Check(string account, DateOnly from, DateOnly to,
        List<WorkSchedule> schedules, List<DateOnly> daysOff, List<Balance> balances, DateOnly today)
    {
        if (to < from)
            return new RequestCheck(0, [], ["The end date is before the start date"], []);

        if (from.Year < CalendarService.FirstYear || to.Year > CalendarService.LastYear)
            return new RequestCheck(0, [], [CalendarService.YearError], []);

        if (to > from.AddYears(1))
            return new RequestCheck(0, [], ["A request can be at most 1 year long"], []);

        // The holiday years of the chosen account, oldest first, and the hours left in each.
        var years = balances.Where(b => b.Account == account).OrderBy(b => b.PeriodStart).ToList();
        var left = years.ToDictionary(b => b.PeriodStart, b => b.Remaining);
        var taken = new Dictionary<DateOnly, decimal>();

        decimal hours = 0;
        var summerDays = 0;
        var notEnough = false;

        for (var day = from; day <= to; day = day.AddDays(1))
        {
            // A day costs the hours the employee would have worked. Weekends and days off cost nothing.
            var free = day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday || daysOff.Contains(day);
            var cost = free ? 0 : HoursOn(HolidayCalculator.ScheduleOn(day, schedules), day);
            if (cost == 0)
                continue;

            hours += cost;
            if (day.Month is >= 5 and <= 9)
                summerDays++;

            // Take the cost from the oldest holiday years that can be used on this day.
            foreach (var year in years.Where(y => y.UsableFrom <= day && day <= y.Expires))
            {
                var take = Math.Min(cost, left[year.PeriodStart]);
                if (take <= 0)
                    continue;

                left[year.PeriodStart] -= take;
                taken[year.PeriodStart] = taken.GetValueOrDefault(year.PeriodStart) + take;
                cost -= take;
                if (cost == 0)
                    break;
            }

            if (cost > 0)
                notEnough = true;
        }

        var errors = new List<string>();
        if (hours == 0)
            errors.Add("The request costs 0 hours");
        else if (notEnough)
            errors.Add("Not enough holiday left that can be used on those days");

        // Summer holiday (15 working days or more between 1 May and 30 September) needs 3 months' notice.
        // Other holiday needs 1 month.
        var warnings = new List<string>();
        if (summerDays >= 15 && from < today.AddMonths(3))
            warnings.Add("Summer holiday should be requested 3 months ahead");
        else if (summerDays < 15 && from < today.AddMonths(1))
            warnings.Add("Holiday should be requested 1 month ahead");

        var takenList = taken.OrderBy(t => t.Key).Select(t => new HoursTaken(t.Key, t.Value)).ToList();
        return new RequestCheck(hours, takenList, errors, warnings);
    }

    // Weekdays only: weekends never count as holiday days.
    private static decimal HoursOn(WorkSchedule s, DateOnly day) => day.DayOfWeek switch
    {
        DayOfWeek.Monday => s.Monday,
        DayOfWeek.Tuesday => s.Tuesday,
        DayOfWeek.Wednesday => s.Wednesday,
        DayOfWeek.Thursday => s.Thursday,
        _ => s.Friday,
    };
}
