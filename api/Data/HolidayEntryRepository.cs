using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;

namespace Data;

// The holiday ledger: every change to a holiday balance.
public interface IHolidayEntryRepository
{
    Task AddAsync(HolidayEntry entry);
    Task AddEarnedAsync(HolidayEntry entry);
    Task<List<HolidayEntry>> GetAsync(Guid userId);
    Task DeleteEarnedFromAsync(Guid userId, DateOnly from);
}

public class HolidayEntryRepository(AppDataConnection db) : IHolidayEntryRepository
{
    public Task AddAsync(HolidayEntry entry) => db.InsertAsync(entry);

    // Skips a month that is already saved, e.g. when two requests add it at once
    // (see the index holiday_entries_earned_once in schema.sql).
    public Task AddEarnedAsync(HolidayEntry entry) => db.ExecuteAsync(
        """
        INSERT INTO holiday_entries (id, user_id, account, period_start, date, type, hours)
        VALUES (@id, @userId, @account, @periodStart, @date, 'Earned', @hours)
        ON CONFLICT DO NOTHING
        """,
        new DataParameter("id", entry.Id),
        new DataParameter("userId", entry.UserId),
        new DataParameter("account", entry.Account),
        new DataParameter("periodStart", entry.PeriodStart),
        new DataParameter("date", entry.Date),
        new DataParameter("hours", entry.Hours));

    public Task<List<HolidayEntry>> GetAsync(Guid userId) =>
        db.GetTable<HolidayEntry>().Where(e => e.UserId == userId).OrderBy(e => e.Date).ToListAsync();

    // Earned rows are only a saved calculation. When the employment dates or the schedule change,
    // the rows from that date are deleted. The next time the balance is read, they are added again with the new values.
    public Task DeleteEarnedFromAsync(Guid userId, DateOnly from) =>
        db.GetTable<HolidayEntry>()
            // "Earned" is written out: the Data layer can't see Business's EntryTypes.
            .Where(e => e.UserId == userId && e.Type == "Earned" && e.Date >= from)
            .DeleteAsync();
}
