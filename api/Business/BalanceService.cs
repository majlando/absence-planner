using Data;

namespace Business;

// One account in one holiday year. Earned includes the opening balance, corrections and transfers.
public record Balance(
    string Account, DateOnly PeriodStart, DateOnly UsableFrom, DateOnly Expires,
    decimal Earned, decimal Used, decimal Remaining);

public record EmployeeBalances(Employee Employee, List<Balance> Balances);

// Holiday balances. Earned holiday for finished months is added when a balance is read.
public class BalanceService(IHolidayEntryRepository entries, IEmployeeRepository employees, IRuleRepository rules)
{
    // The balances of one employee, or null if the user has no employment details.
    public async Task<List<Balance>?> GetAsync(Guid userId, DateOnly today)
    {
        var employee = await employees.GetAsync(userId);
        if (employee is null)
            return null;

        await AddEarnedAsync(employee, await rules.GetAllAsync(), today);
        return Summarize(await entries.GetAsync(userId), today);
    }

    public async Task<List<EmployeeBalances>> GetAllAsync(DateOnly today)
    {
        var allRules = await rules.GetAllAsync();
        var result = new List<EmployeeBalances>();
        foreach (var employee in await employees.GetAllAsync())
        {
            await AddEarnedAsync(employee, allRules, today);
            result.Add(new EmployeeBalances(employee, Summarize(await entries.GetAsync(employee.UserId), today)));
        }

        return result.OrderBy(e => e.Employee.Name).ToList();
    }

    // An opening balance or a correction. The date decides which holiday year it belongs to.
    public async Task<string?> AddEntryAsync(Guid userId, string account, string type, DateOnly date, decimal hours)
    {
        if (await employees.GetAsync(userId) is null)
            return "The user has no employment details";

        if (hours == 0)
            return "Hours can't be 0";

        // Also stops year 1 (a missing date), where the holiday year would start in year 0 and crash.
        if (date.Year < CalendarService.FirstYear || date.Year > CalendarService.LastYear)
            return CalendarService.YearError;

        await entries.AddAsync(new HolidayEntry
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Account = account,
            PeriodStart = HolidayPeriods.Start(account, date),
            Date = date,
            Type = type,
            Hours = hours,
        });
        return null;
    }

    // Adds the holiday earned in each finished month that isn't saved yet.
    private async Task AddEarnedAsync(Employee employee, List<Rule> allRules, DateOnly today)
    {
        var saved = (await entries.GetAsync(employee.UserId))
            .Where(e => e.Type == EntryTypes.Earned)
            .Select(e => e.Date)
            .ToHashSet();
        var schedules = await employees.GetSchedulesAsync(employee.UserId);

        // Earned entries are dated on the month's last day, so that date shows whether a month is already saved.
        foreach (var month in FinishedMonths(employee, allRules, today))
        {
            var lastDay = month.AddMonths(1).AddDays(-1);
            if (saved.Contains(lastDay))
                continue;

            var earned = HolidayCalculator.ForMonth(month.Year, month.Month, employee, schedules, allRules);
            await entries.AddEarnedAsync(Earned(employee.UserId, HolidayAccounts.Weeks1To5, lastDay, earned.Weeks1To5));
            await entries.AddEarnedAsync(Earned(employee.UserId, HolidayAccounts.Week6, lastDay, earned.Week6));
        }
    }

    private static HolidayEntry Earned(Guid userId, string account, DateOnly lastDay, decimal hours) => new()
    {
        Id = Guid.NewGuid(),
        UserId = userId,
        Account = account,
        PeriodStart = HolidayPeriods.Start(account, lastDay),
        Date = lastDay,
        Type = EntryTypes.Earned,
        Hours = hours,
    };

    // The first day of each month the employee earned holiday in, up to last month.
    // Months before the earning rules started are skipped: the opening balance covers them.
    public static List<DateOnly> FinishedMonths(Employee employee, List<Rule> allRules, DateOnly today)
    {
        var rulesStart = new[] { RuleNames.DaysEarnedPerMonth, RuleNames.Week6HoursEarnedPerMonth }
            .Max(name => allRules.Where(r => r.Name == name).Min(r => r.StartDate));
        var from = employee.StartDate > rulesStart ? employee.StartDate : rulesStart;

        var month = new DateOnly(from.Year, from.Month, 1);
        if (month < rulesStart)
            month = month.AddMonths(1);

        var months = new List<DateOnly>();
        while (month.AddMonths(1) <= today && (employee.EndDate is null || month <= employee.EndDate))
        {
            months.Add(month);
            month = month.AddMonths(1);
        }

        return months;
    }

    // One balance per account and holiday year. Expired holiday years are left out.
    // Used entries have negative hours; every other type counts as earned.
    public static List<Balance> Summarize(List<HolidayEntry> all, DateOnly today) => all
        .GroupBy(e => (e.Account, e.PeriodStart))
        .Select(g => new Balance(
            g.Key.Account,
            g.Key.PeriodStart,
            HolidayPeriods.UsableFrom(g.Key.Account, g.Key.PeriodStart),
            HolidayPeriods.Expires(g.Key.Account, g.Key.PeriodStart),
            g.Where(e => e.Type != EntryTypes.Used).Sum(e => e.Hours),
            -g.Where(e => e.Type == EntryTypes.Used).Sum(e => e.Hours),
            g.Sum(e => e.Hours)))
        .Where(b => b.Expires >= today)
        .OrderBy(b => b.Account == HolidayAccounts.Week6) // weeks 1–5 first
        .ThenBy(b => b.PeriodStart)
        .ToList();
}
