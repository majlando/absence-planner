using LinqToDB;
using LinqToDB.Async;

namespace Data;

// The configurable rules (see RuleNames for the full list).
public interface IRuleRepository
{
    Task<List<Rule>> GetAllAsync();
}

public class RuleRepository(AppDataConnection db) : IRuleRepository
{
    public Task<List<Rule>> GetAllAsync() =>
        db.GetTable<Rule>().OrderBy(r => r.Name).ThenBy(r => r.StartDate).ToListAsync();
}
