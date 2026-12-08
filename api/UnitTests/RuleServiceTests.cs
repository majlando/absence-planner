using Business;
using Data;

namespace UnitTests;

public class RuleServiceTests
{
    // The raised supplement went from 0.95% to 1.48% on 1 May 2024.
    private static readonly List<Rule> Rules =
    [
        new Rule { Id = Guid.NewGuid(), Name = RuleNames.RaisedSupplementPercent, Value = 0.95m, StartDate = new DateOnly(2020, 9, 1) },
        new Rule { Id = Guid.NewGuid(), Name = RuleNames.RaisedSupplementPercent, Value = 1.48m, StartDate = new DateOnly(2024, 5, 1) },
    ];

    [Fact]
    public void Uses_the_value_that_was_valid_on_the_day()
    {
        // Act
        var before = RuleService.ValueOn(Rules, RuleNames.RaisedSupplementPercent, new DateOnly(2024, 4, 30));
        var from = RuleService.ValueOn(Rules, RuleNames.RaisedSupplementPercent, new DateOnly(2024, 5, 1));

        // Assert
        Assert.Equal(0.95m, before);
        Assert.Equal(1.48m, from);
    }
}
