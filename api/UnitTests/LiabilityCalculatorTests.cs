using Business;
using Data;

namespace UnitTests;

// The examples are calculated by hand. Today is 15 October 2026.
public class LiabilityCalculatorTests
{
    // The Business Esbjerg rules. The raised supplement went from 0.95% to 1.48% on 1 May 2024.
    private static readonly List<Rule> Rules =
    [
        new() { Name = RuleNames.HolidayPayPercent, Value = 12.5m, StartDate = new DateOnly(2020, 9, 1) },
        new() { Name = RuleNames.Week6PayPercent, Value = 2.5m, StartDate = new DateOnly(2020, 9, 1) },
        new() { Name = RuleNames.SupplementPercent, Value = 1m, StartDate = new DateOnly(2020, 9, 1) },
        new() { Name = RuleNames.RaisedSupplementPercent, Value = 0.95m, StartDate = new DateOnly(2020, 9, 1) },
        new() { Name = RuleNames.RaisedSupplementPercent, Value = 1.48m, StartDate = new DateOnly(2024, 5, 1) },
    ];

    private static readonly DateOnly Today = new(2026, 10, 15);

    private static readonly Employee Anna = new() { Name = "Anna", StartDate = new DateOnly(2024, 1, 1) };

    // 40,000 DKK every month.
    private static readonly List<Salary> Salaries = [new() { StartDate = new DateOnly(2024, 1, 1), Monthly = 40000 }];

    private static Balance Weeks1To5(DateOnly start, decimal earned, decimal used) =>
        new(HolidayAccounts.Weeks1To5, start, start, start, earned, used, earned - used);

    private static Balance Week6(DateOnly start, decimal earned, decimal used) =>
        new(HolidayAccounts.Week6, start, start, start, earned, used, earned - used);

    [Fact]
    public void Weeks_1_to_5_half_taken()
    {
        // 12 months × 40,000 = 480,000. Half of 184.704 hours is taken.
        var balance = Weeks1To5(new DateOnly(2025, 9, 1), 184.704m, 92.352m);

        var liability = LiabilityCalculator.ForBalance(balance, Anna, Salaries, Rules, Today);

        Assert.Equal(480000m, liability.Salary);
        Assert.Equal(0.5m, liability.Share);
        Assert.Equal(30000m, liability.HolidayPay); // 480,000 × 12.5% × 0.5
        Assert.Equal(5952m, liability.Supplement); // 480,000 × (1% + 1.48%) × 0.5
    }

    [Fact]
    public void Weeks_1_to_5_only_counts_finished_months()
    {
        // Only September is finished. October is the current month.
        var balance = Weeks1To5(new DateOnly(2026, 9, 1), 15.392m, 0);

        var liability = LiabilityCalculator.ForBalance(balance, Anna, Salaries, Rules, Today);

        Assert.Equal(40000m, liability.Salary);
        Assert.Equal(5000m, liability.HolidayPay); // 40,000 × 12.5%
        Assert.Equal(992m, liability.Supplement); // 40,000 × 2.48%
    }

    [Fact]
    public void Week_6_one_day_taken()
    {
        // 7.4 of 36.996 hours taken. 480,000 × 2.5% = 12,000 × 29.596 / 36.996.
        var balance = Week6(new DateOnly(2025, 1, 1), 36.996m, 7.4m);

        var liability = LiabilityCalculator.ForBalance(balance, Anna, Salaries, Rules, Today);

        Assert.Equal(480000m, liability.Salary);
        Assert.Equal(9599.74m, liability.HolidayPay);
        Assert.Equal(0m, liability.Supplement); // no supplement on week 6
    }

    [Fact]
    public void Week_6_this_year_so_far()
    {
        // January–September: 9 × 40,000 = 360,000 × 2.5%.
        var balance = Week6(new DateOnly(2026, 1, 1), 27.747m, 0);

        var liability = LiabilityCalculator.ForBalance(balance, Anna, Salaries, Rules, Today);

        Assert.Equal(360000m, liability.Salary);
        Assert.Equal(9000m, liability.HolidayPay);
    }

    [Fact]
    public void Salary_change_and_rule_change_count_from_their_dates()
    {
        // 2023/24: 30,000 until April 2024, 40,000 from May 2024 (the same day as the raised supplement changed).
        var employee = new Employee { Name = "Bo", StartDate = new DateOnly(2023, 9, 1) };
        List<Salary> salaries =
        [
            new() { StartDate = new DateOnly(2023, 9, 1), Monthly = 30000 },
            new() { StartDate = new DateOnly(2024, 5, 1), Monthly = 40000 },
        ];
        var balance = Weeks1To5(new DateOnly(2023, 9, 1), 184.704m, 0);

        var liability = LiabilityCalculator.ForBalance(balance, employee, salaries, Rules, Today);

        // 8 × 30,000 = 240,000 and 4 × 40,000 = 160,000.
        Assert.Equal(400000m, liability.Salary);
        Assert.Equal(50000m, liability.HolidayPay); // 400,000 × 12.5%
        Assert.Equal(4680m + 3968m, liability.Supplement); // 240,000 × 1.95% + 160,000 × 2.48%
    }

    [Fact]
    public void Only_days_employed_count()
    {
        // Started on 16 September 2025: half of September (15 of 30 days) and the 11 months after.
        var employee = new Employee { Name = "Carl", StartDate = new DateOnly(2025, 9, 16) };
        var balance = Weeks1To5(new DateOnly(2025, 9, 1), 100m, 0);

        var liability = LiabilityCalculator.ForBalance(balance, employee, Salaries, Rules, Today);

        Assert.Equal(460000m, liability.Salary); // 20,000 + 11 × 40,000
    }

    [Fact]
    public void Nothing_earned_is_worth_nothing()
    {
        var balance = Weeks1To5(new DateOnly(2026, 9, 1), 0, 0);

        var liability = LiabilityCalculator.ForBalance(balance, Anna, Salaries, Rules, Today);

        Assert.Equal(0m, liability.Share);
        Assert.Equal(0m, liability.HolidayPay);
        Assert.Equal(0m, liability.Supplement);
    }
}
