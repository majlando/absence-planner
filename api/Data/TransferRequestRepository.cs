using LinqToDB;
using LinqToDB.Async;

namespace Data;

// Requests to move holiday hours from one holiday year to the next.
public interface ITransferRequestRepository
{
    Task<TransferRequest?> GetAsync(Guid id);
    Task<List<TransferRequest>> GetForUserAsync(Guid userId);
    Task<List<TransferRequest>> GetWithStatusAsync(string status);
    Task AddAsync(TransferRequest transfer);
    Task<bool> ChangeStatusAsync(Guid id, string from, string to, string? comment);
}

public class TransferRequestRepository(AppDataConnection db) : ITransferRequestRepository
{
    public Task<TransferRequest?> GetAsync(Guid id) =>
        db.GetTable<TransferRequest>().FirstOrDefaultAsync(t => t.Id == id);

    public Task<List<TransferRequest>> GetForUserAsync(Guid userId) =>
        db.GetTable<TransferRequest>().Where(t => t.UserId == userId).OrderBy(t => t.PeriodStart).ToListAsync();

    public Task<List<TransferRequest>> GetWithStatusAsync(string status) =>
        db.GetTable<TransferRequest>().Where(t => t.Status == status).OrderBy(t => t.PeriodStart).ToListAsync();

    public Task AddAsync(TransferRequest transfer) => db.InsertAsync(transfer);

    // Only changes the status if it is still "from", like HolidayRequestRepository.
    public async Task<bool> ChangeStatusAsync(Guid id, string from, string to, string? comment) =>
        await db.GetTable<TransferRequest>()
            .Where(t => t.Id == id && t.Status == from)
            .Set(t => t.Status, to)
            .Set(t => t.Comment, comment)
            .UpdateAsync() > 0;
}
