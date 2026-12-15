using System.Data.Common;
using LinqToDB.Data;

namespace Data;

// A quick check that the database is reachable. Used by the /api/health endpoint.
public interface IHealthRepository
{
    Task<bool> CanConnectAsync();
}

public class HealthRepository(AppDataConnection db) : IHealthRepository
{
    public async Task<bool> CanConnectAsync()
    {
        try
        {
            return await db.ExecuteAsync<int>("SELECT 1") == 1;
        }
        catch (DbException)
        {
            return false;
        }
    }
}
