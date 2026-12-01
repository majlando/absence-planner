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
    public void Uses_the_old_value_before_the_change()
    {
        Assert.Equal(0.95m, RuleService.ValueOn(Rules, RuleNames.RaisedSupplementPercent, new DateOnly(2024, 4, 30)));
    }

    [Fact]
    public void Uses_the_new_value_from_the_start_date()
    {
        Assert.Equal(1.48m, RuleService.ValueOn(Rules, RuleNames.RaisedSupplementPercent, new DateOnly(2024, 5, 1)));
    }

    [Fact]
    public void No_value_before_the_first_start_date_throws()
    {
        Assert.Throws<InvalidOperationException>(() =>
            RuleService.ValueOn(Rules, RuleNames.RaisedSupplementPercent, new DateOnly(2020, 8, 31)));
    }
}
