using Data;

namespace Business;

// The configurable rules (RuleNames). A rule can change over time, so each value has a start date.
public class RuleService(IRuleRepository rules)
{
    public Task<List<Rule>> GetAllAsync() => rules.GetAllAsync();

    // The value of a rule on a date: the row with the latest start date on or before that date.
    public static decimal ValueOn(List<Rule> all, string name, DateOnly date)
    {
        var rule = all
            .Where(r => r.Name == name && r.StartDate <= date)
            .MaxBy(r => r.StartDate);

        return rule?.Value ?? throw new InvalidOperationException($"Rule {name} has no value on {date}");
    }
}
