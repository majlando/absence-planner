using Business;

// The configurable holiday rules, for the admin's Rules page.
public static class RuleEndpoints
{
    public static void MapRuleEndpoints(this WebApplication app)
    {
        // Only admins may see the rules.
        var rules = app.MapGroup("/api/rules").RequireAuthorization(policy => policy.RequireRole(Roles.Admin));

        rules.MapGet("", async (RuleService service) =>
                (await service.GetAllAsync()).Select(r =>
                {
                    // A rule without a description (there shouldn't be any) shows its code name.
                    var text = RuleNames.Texts.GetValueOrDefault(r.Name) ?? new RuleText(r.Name, "", "");
                    return new RuleResponse(r.Id, r.Name, text.Label, text.Unit, text.Explanation, r.Value, r.StartDate);
                }))
            .Produces<IEnumerable<RuleResponse>>();
    }
}

// Name is the code name. Label, Unit and Explanation are the rule in plain words.
public record RuleResponse(Guid Id, string Name, string Label, string Unit, string Explanation, decimal Value, DateOnly StartDate);
