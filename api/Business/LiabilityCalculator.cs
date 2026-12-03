using Data;

namespace Business;

// What the holiday left in one balance is worth in DKK.
// Salary is the salary earned in the period. Share is the part of the earned hours not taken yet.
public record Liability(string Account, DateOnly PeriodStart, decimal Salary, decimal Share, decimal HolidayPay, decimal Supplement);

// The holiday liability (docs/case.md): what the company would owe if the employee left today.
public static class LiabilityCalculator
{
    // Weeks 1–5: 12.5% of the salary, plus the supplement (1% + raised supplement).
    // Week 6: 2.5% of the salary, no supplement.
    // Both are multiplied by the share of the earned hours not taken yet.
    public static Liability ForBalance(Balance balance, Employee employee, List<Salary> salaries, List<Rule> rules, DateOnly today)
    {
        var isWeek6 = balance.Account == HolidayAccounts.Week6;
        decimal salary = 0;
        decimal holidayPay = 0;
        decimal supplement = 0;

        // Each day earns its share of the month's salary, with the percentages that applied on that day.
        foreach (var date in CountedDays(balance, employee, today))
        {
            var dailySalary = SalaryOn(date, salaries) / DateTime.DaysInMonth(date.Year, date.Month);
            salary += dailySalary;

            if (isWeek6)
            {
                holidayPay += dailySalary * RuleService.ValueOn(rules, RuleNames.Week6PayPercent, date) / 100;
            }
            else
            {
                holidayPay += dailySalary * RuleService.ValueOn(rules, RuleNames.HolidayPayPercent, date) / 100;
                var supplementPercent = RuleService.ValueOn(rules, RuleNames.SupplementPercent, date)
                    + RuleService.ValueOn(rules, RuleNames.RaisedSupplementPercent, date);
                supplement += dailySalary * supplementPercent / 100;
            }
        }

        var share = ShareNotTaken(balance);
        return new Liability(
            balance.Account,
            balance.PeriodStart,
            Math.Round(salary, 2),
            share,
            Math.Round(holidayPay * share, 2),
            Math.Round(supplement * share, 2));
    }

    // Remaining ÷ earned, between 0 and 1.
    public static decimal ShareNotTaken(Balance balance)
    {
        if (balance.Earned <= 0)
            return 0;

        return Math.Clamp(balance.Remaining / balance.Earned, 0, 1);
    }

    // The salary on a date: the latest one that has started. 0 before the first salary.
    public static decimal SalaryOn(DateOnly date, List<Salary> salaries) =>
        salaries.Where(s => s.StartDate <= date).MaxBy(s => s.StartDate)?.Monthly ?? 0;

    // The days the employee was employed in the period, up to the end of last month.
    // The current month isn't counted, just like holiday isn't earned for it yet.
    private static IEnumerable<DateOnly> CountedDays(Balance balance, Employee employee, DateOnly today)
    {
        var periodEnd = balance.PeriodStart.AddYears(1).AddDays(-1);
        var lastMonthEnd = new DateOnly(today.Year, today.Month, 1).AddDays(-1);
        var last = periodEnd < lastMonthEnd ? periodEnd : lastMonthEnd;

        for (var date = balance.PeriodStart; date <= last; date = date.AddDays(1))
        {
            var employed = date >= employee.StartDate && (employee.EndDate is null || date <= employee.EndDate);
            if (employed)
                yield return date;
        }
    }
}
