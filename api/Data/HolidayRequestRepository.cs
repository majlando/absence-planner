using LinqToDB;
using LinqToDB.Async;

namespace Data;

public interface IHolidayRequestRepository
{
    Task<HolidayRequest?> GetAsync(Guid id);
    Task<List<HolidayRequest>> GetForUserAsync(Guid userId);
    Task<List<HolidayRequest>> GetWithStatusAsync(string status);
    Task<List<HolidayRequest>> GetBetweenAsync(DateOnly from, DateOnly to, string[] statuses);
    Task AddAsync(HolidayRequest request);
    Task<bool> ChangeStatusAsync(Guid id, string from, string to, string? comment);
}

public class HolidayRequestRepository(AppDataConnection db) : IHolidayRequestRepository
{
    public Task<HolidayRequest?> GetAsync(Guid id) =>
        db.GetTable<HolidayRequest>().FirstOrDefaultAsync(r => r.Id == id);

    public Task<List<HolidayRequest>> GetForUserAsync(Guid userId) =>
        db.GetTable<HolidayRequest>().Where(r => r.UserId == userId).OrderBy(r => r.StartDate).ToListAsync();

    public Task<List<HolidayRequest>> GetWithStatusAsync(string status) =>
        db.GetTable<HolidayRequest>().Where(r => r.Status == status).OrderBy(r => r.StartDate).ToListAsync();

    // Requests with one of the statuses that have at least one day from "from" to "to".
    public Task<List<HolidayRequest>> GetBetweenAsync(DateOnly from, DateOnly to, string[] statuses) =>
        db.GetTable<HolidayRequest>()
            .Where(r => r.StartDate <= to && r.EndDate >= from && statuses.Contains(r.Status))
            .OrderBy(r => r.StartDate)
            .ToListAsync();

    public Task AddAsync(HolidayRequest request) => db.InsertAsync(request);

    // Only changes the status if it is still "from". Returns false if it wasn't,
    // e.g. when two people approve the same request at the same time.
    public async Task<bool> ChangeStatusAsync(Guid id, string from, string to, string? comment) =>
        await db.GetTable<HolidayRequest>()
            .Where(r => r.Id == id && r.Status == from)
            .Set(r => r.Status, to)
            .Set(r => r.Comment, comment)
            .UpdateAsync() > 0;
}
