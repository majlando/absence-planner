using LinqToDB;
using LinqToDB.Async;

namespace Data;

// The holiday ledger: every change to a holiday balance.
public interface IHolidayEntryRepository
{
    Task AddAsync(HolidayEntry entry);
    Task<List<HolidayEntry>> GetAsync(Guid userId);
}

public class HolidayEntryRepository(AppDataConnection db) : IHolidayEntryRepository
{
    public Task AddAsync(HolidayEntry entry) => db.InsertAsync(entry);

    public Task<List<HolidayEntry>> GetAsync(Guid userId) =>
        db.GetTable<HolidayEntry>().Where(e => e.UserId == userId).OrderBy(e => e.Date).ToListAsync();
}
