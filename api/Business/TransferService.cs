using Data;

namespace Business;

// A transfer request and the name of the employee who asked.
public record NamedTransfer(TransferRequest Transfer, string Name);

// Moving up to 1 week of weeks 1–5 holiday to the next holiday year (docs/case.md).
// It works like a holiday request: the employee asks, and accounting approves or rejects.
// The methods that change data return an error message, or null when everything went well.
public class TransferService(
    AppDataConnection db,
    ITransferRequestRepository transfers,
    IEmployeeRepository employees,
    IHolidayEntryRepository entries,
    BalanceService balanceService)
{
    public async Task<string?> AskAsync(Guid userId, DateOnly periodStart, decimal hours, DateOnly today)
    {
        var error = await CheckAsync(userId, periodStart, hours, today);
        if (error != null)
            return error;

        // One transfer per holiday year, so the total can never be more than 1 week.
        var mine = await transfers.GetForUserAsync(userId);
        if (mine.Any(t => t.PeriodStart == periodStart && t.Status != RequestStatuses.Rejected))
            return "You have already asked to transfer from this holiday year";

        await transfers.AddAsync(new TransferRequest
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            PeriodStart = periodStart,
            Hours = hours,
            Status = RequestStatuses.Pending,
        });
        return null;
    }

    public Task<TransferRequest?> GetAsync(Guid id) => transfers.GetAsync(id);

    public async Task<List<NamedTransfer>> GetMineAsync(Guid userId) =>
        await WithNamesAsync(await transfers.GetForUserAsync(userId));

    public async Task<List<NamedTransfer>> GetPendingAsync() =>
        await WithNamesAsync(await transfers.GetWithStatusAsync(RequestStatuses.Pending));

    // Moves the hours: subtracts them from this holiday year and adds them to the next.
    public async Task<string?> ApproveAsync(TransferRequest transfer, Guid me, string? comment, DateOnly today)
    {
        var error = CantDecide(transfer, me);
        if (error != null)
            return error;

        // Check again: some of the hours may have been used since.
        error = await CheckAsync(transfer.UserId, transfer.PeriodStart, transfer.Hours, today);
        if (error != null)
            return error;

        // The status and both entries are saved together or not at all.
        await using var transaction = await db.BeginTransactionAsync();

        if (!await transfers.ChangeStatusAsync(transfer.Id, RequestStatuses.Pending, RequestStatuses.Approved, comment))
            return "Only pending transfers can be changed";

        await entries.AddAsync(Entry(transfer, transfer.PeriodStart, -transfer.Hours, today));
        await entries.AddAsync(Entry(transfer, transfer.PeriodStart.AddYears(1), transfer.Hours, today));

        await transaction.CommitAsync();
        return null;
    }

    public async Task<string?> RejectAsync(TransferRequest transfer, Guid me, string? comment)
    {
        var error = CantDecide(transfer, me);
        if (error != null)
            return error;

        return await transfers.ChangeStatusAsync(transfer.Id, RequestStatuses.Pending, RequestStatuses.Rejected, comment)
            ? null
            : "Only pending transfers can be changed";
    }

    // Checks the transfer rules. Returns null when everything is OK.
    private async Task<string?> CheckAsync(Guid userId, DateOnly periodStart, decimal hours, DateOnly today)
    {
        var balances = await balanceService.GetAsync(userId, today);
        if (balances is null)
            return "No employment registered";

        if (hours <= 0)
            return "Hours must be more than 0";

        // Expired holiday years are not in the balances.
        var year = balances.SingleOrDefault(b => b.Account == HolidayAccounts.Weeks1To5 && b.PeriodStart == periodStart);
        if (year is null || year.Remaining <= 0)
            return "There is no holiday left in that holiday year";

        if (hours > year.Remaining)
            return $"There are only {year.Remaining:0.00} hours left in that holiday year";

        // 1 week = the hours of the employee's own week today, e.g. 37 hours full time.
        var week = HolidayCalculator.WeekHours(HolidayCalculator.ScheduleOn(today, await employees.GetSchedulesAsync(userId)));
        if (hours > week)
            return $"At most 1 week ({week:0.00} hours) can be transferred";

        return null;
    }

    private static string? CantDecide(TransferRequest transfer, Guid me)
    {
        if (transfer.UserId == me)
            return "You can't approve or reject your own transfer";

        return transfer.Status == RequestStatuses.Pending ? null : "Only pending transfers can be changed";
    }

    private static HolidayEntry Entry(TransferRequest transfer, DateOnly periodStart, decimal hours, DateOnly today) => new()
    {
        Id = Guid.NewGuid(),
        UserId = transfer.UserId,
        Account = HolidayAccounts.Weeks1To5,
        PeriodStart = periodStart,
        Date = today,
        Type = EntryTypes.Transfer,
        Hours = hours,
    };

    private async Task<List<NamedTransfer>> WithNamesAsync(List<TransferRequest> list)
    {
        var names = (await employees.GetAllAsync()).ToDictionary(e => e.UserId, e => e.Name);
        return list.Select(t => new NamedTransfer(t, names[t.UserId])).ToList();
    }
}
