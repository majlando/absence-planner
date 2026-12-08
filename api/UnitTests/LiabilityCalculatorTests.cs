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

    [Fact]
    public void Weeks_1_to_5_half_taken()
    {
        // Arrange: 12 months × 40,000 = 480,000. Half of 184.704 hours is taken.
        var balance = Weeks1To5(new DateOnly(2025, 9, 1), 184.704m, 92.352m);

        // Act
        var liability = LiabilityCalculator.ForBalance(balance, Anna, Salaries, Rules, Today);

        // Assert
        Assert.Equal(480000m, liability.Salary);
        Assert.Equal(0.5m, liability.Share);
        Assert.Equal(30000m, liability.HolidayPay); // 480,000 × 12.5% × 0.5
        Assert.Equal(5952m, liability.Supplement); // 480,000 × (1% + 1.48%) × 0.5
    }
}
