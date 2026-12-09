using Business;
using Data;

namespace UnitTests;

public class RuleServiceTests
{
    // A rule that changes on 1 May 2024 (made-up values).
    private static readonly List<Rule> Rules =
    [
        new Rule { Id = Guid.NewGuid(), Name = RuleNames.DaysEarnedPerMonth, Value = 2.08m, StartDate = new DateOnly(2020, 9, 1) },
        new Rule { Id = Guid.NewGuid(), Name = RuleNames.DaysEarnedPerMonth, Value = 2.5m, StartDate = new DateOnly(2024, 5, 1) },
    ];

    [Fact]
    public void Uses_the_value_that_was_valid_on_the_day()
    {
        // Act
        var before = RuleService.ValueOn(Rules, RuleNames.DaysEarnedPerMonth, new DateOnly(2024, 4, 30));
        var from = RuleService.ValueOn(Rules, RuleNames.DaysEarnedPerMonth, new DateOnly(2024, 5, 1));

        // Assert
        Assert.Equal(2.08m, before);
        Assert.Equal(2.5m, from);
    }
}
