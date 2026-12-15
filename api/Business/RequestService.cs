using Data;

namespace Business;

// A request and the name of the employee who made it.
public record NamedRequest(HolidayRequest Request, string Name);

// The rules' result, and the balances if the request is approved.
public record CheckResult(RequestCheck Check, List<Balance> BalancesAfter);

// Holiday requests. The methods that change data return an error message, or null when everything went well.
public class RequestService(
    AppDataConnection db,
    IHolidayRequestRepository requests,
    IEmployeeRepository employees,
    IHolidayEntryRepository entries,
    BalanceService balanceService,
    CalendarService calendar,
    IRuleRepository rules)
{
    private const string OnlyPending = "Only pending requests can be changed";

    // Checks a request without saving it. Returns null if the user has no employment details.
    public async Task<CheckResult?> CheckAsync(Guid userId, string account, DateOnly from, DateOnly to, DateOnly today)
    {
        var balances = await balanceService.GetAsync(userId, today);
        if (balances is null)
            return null;

        var schedules = await employees.GetSchedulesAsync(userId);
        var mine = await requests.GetForUserAsync(userId);

        // Pending requests hold their hours, so two requests can't use the same hours.
        foreach (var pending in mine.Where(r => r.Status == RequestStatuses.Pending))
        {
            var taken = (await RunRulesAsync(pending.Account, pending.StartDate, pending.EndDate, schedules, balances, today)).Taken;
            balances = Subtract(balances, pending.Account, taken);
        }

        var check = await RunRulesAsync(account, from, to, schedules, balances, today);

        // A day can only be holiday once, so it can't be in two requests that are pending or approved.
        var overlaps = mine.Any(r => IsHoliday(r.Status) && r.StartDate <= to && r.EndDate >= from);
        if (overlaps)
            check.Errors.Insert(0, "You already have holiday on some of these days");

        return new CheckResult(check, Subtract(balances, account, check.Taken));
    }

    // Saves a request that has been checked without errors.
    public async Task<NamedRequest> CreateAsync(Guid userId, string account, DateOnly from, DateOnly to, decimal hours)
    {
        var request = new HolidayRequest
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Account = account,
            StartDate = from,
            EndDate = to,
            Hours = hours,
            Status = RequestStatuses.Pending,
        };
        await requests.AddAsync(request);
        return new NamedRequest(request, (await employees.GetAsync(userId))!.Name);
    }

    public Task<HolidayRequest?> GetAsync(Guid id) => requests.GetAsync(id);

    public async Task<List<NamedRequest>> GetMineAsync(Guid userId) =>
        await WithNamesAsync(await requests.GetForUserAsync(userId));

    // What accounting must decide on: new requests and requests to cancel approved holiday.
    public async Task<List<NamedRequest>> GetPendingAsync()
    {
        var pending = await requests.GetWithStatusAsync(RequestStatuses.Pending);
        var cancel = await requests.GetWithStatusAsync(RequestStatuses.CancelRequested);
        return await WithNamesAsync(pending.Concat(cancel).OrderBy(r => r.StartDate).ToList());
    }

    // Pending and approved requests with at least one day between "from" and "to".
    public async Task<List<NamedRequest>> GetBetweenAsync(DateOnly from, DateOnly to) =>
        await WithNamesAsync(await requests.GetBetweenAsync(from, to,
            [RequestStatuses.Pending, RequestStatuses.Approved, RequestStatuses.CancelRequested]));

    // Everyone employed at some point between "from" and "to", for the holiday overview.
    public async Task<List<Employee>> GetPeopleAsync(DateOnly from, DateOnly to) =>
        (await employees.GetAllAsync())
            .Where(e => e.StartDate <= to && (e.EndDate is null || e.EndDate >= from))
            .OrderBy(e => e.Name)
            .ToList();

    public async Task<string?> WithdrawAsync(Guid id) =>
        await requests.ChangeStatusAsync(id, RequestStatuses.Pending, RequestStatuses.Withdrawn, null) ? null : OnlyPending;

    // The employee asks accounting to cancel approved holiday that hasn't started yet.
    // It is still holiday until accounting approves the cancellation.
    public async Task<string?> CancelAsync(HolidayRequest request, DateOnly today)
    {
        const string error = "Only approved holiday that hasn't started can be cancelled";
        if (request.StartDate <= today)
            return error;

        return await requests.ChangeStatusAsync(request.Id, RequestStatuses.Approved, RequestStatuses.CancelRequested, request.Comment)
            ? null
            : error;
    }

    // Approves a new request: takes the hours from the balance, one Used entry per holiday year.
    // A request to cancel holiday goes to ApproveCancelAsync instead.
    public async Task<string?> ApproveAsync(HolidayRequest request, Guid me, string? comment, DateOnly today)
    {
        var error = CantDecide(request, me);
        if (error != null)
            return error;

        if (request.Status == RequestStatuses.CancelRequested)
            return await ApproveCancelAsync(request, comment, today);

        // A day can only be holiday once, and a double-click can create two requests for the same days.
        var approved = (await requests.GetForUserAsync(request.UserId))
            .Where(r => r.Status is RequestStatuses.Approved or RequestStatuses.CancelRequested);
        if (approved.Any(r => r.StartDate <= request.EndDate && r.EndDate >= request.StartDate))
            return "The employee already has approved holiday on some of these days";

        // Check again: the balance may have changed since the request was made.
        var balances = (await balanceService.GetAsync(request.UserId, today))!;
        var schedules = await employees.GetSchedulesAsync(request.UserId);
        var check = await RunRulesAsync(request.Account, request.StartDate, request.EndDate, schedules, balances, today);
        if (check.Errors.Count > 0)
            return check.Errors[0];

        // The status and the Used entries are saved together or not at all.
        // Without the transaction, an error halfway would leave an approved request that took no hours.
        await using var transaction = await db.BeginTransactionAsync();

        if (!await requests.ChangeStatusAsync(request.Id, RequestStatuses.Pending, RequestStatuses.Approved, comment))
            return OnlyPending;

        foreach (var taken in check.Taken)
        {
            await entries.AddAsync(new HolidayEntry
            {
                Id = Guid.NewGuid(),
                UserId = request.UserId,
                Account = request.Account,
                PeriodStart = taken.PeriodStart,
                Date = request.StartDate,
                Type = EntryTypes.Used,
                Hours = -taken.Hours,
            });
        }

        await transaction.CommitAsync();
        return null;
    }

    public async Task<string?> RejectAsync(HolidayRequest request, Guid me, string? comment)
    {
        var error = CantDecide(request, me);
        if (error != null)
            return error;

        // Rejecting a cancellation keeps the holiday.
        var (from, to) = request.Status == RequestStatuses.CancelRequested
            ? (RequestStatuses.CancelRequested, RequestStatuses.Approved)
            : (RequestStatuses.Pending, RequestStatuses.Rejected);
        return await requests.ChangeStatusAsync(request.Id, from, to, comment) ? null : OnlyPending;
    }

    // Gives the hours back: new Used entries with positive hours, because entries are never changed.
    // The request's Used entries are found by its start date. Two approved requests can't overlap,
    // and an earlier cancelled request on the same date adds up to 0.
    private async Task<string?> ApproveCancelAsync(HolidayRequest request, string? comment, DateOnly today)
    {
        // By law, holiday that has started can't be cancelled. Accounting can reject the cancellation instead.
        if (request.StartDate <= today)
            return "The holiday has started, so it can't be cancelled";

        var used = (await entries.GetAsync(request.UserId))
            .Where(e => e.Type == EntryTypes.Used && e.Account == request.Account && e.Date == request.StartDate)
            .GroupBy(e => e.PeriodStart)
            .Select(g => new HoursTaken(g.Key, -g.Sum(e => e.Hours)))
            .Where(t => t.Hours != 0)
            .ToList();

        await using var transaction = await db.BeginTransactionAsync();

        if (!await requests.ChangeStatusAsync(request.Id, RequestStatuses.CancelRequested, RequestStatuses.Cancelled, comment))
            return OnlyPending;

        foreach (var taken in used)
        {
            await entries.AddAsync(new HolidayEntry
            {
                Id = Guid.NewGuid(),
                UserId = request.UserId,
                Account = request.Account,
                PeriodStart = taken.PeriodStart,
                Date = request.StartDate,
                Type = EntryTypes.Used,
                Hours = taken.Hours,
            });
        }

        await transaction.CommitAsync();
        return null;
    }

    private static string? CantDecide(HolidayRequest request, Guid me)
    {
        if (request.UserId == me)
            return "You can't approve or reject your own request";

        return request.Status is RequestStatuses.Pending or RequestStatuses.CancelRequested ? null : OnlyPending;
    }

    // Pending, approved and waiting to be cancelled: the days are holiday (or will be).
    private static bool IsHoliday(string status) =>
        status is RequestStatuses.Pending or RequestStatuses.Approved or RequestStatuses.CancelRequested;

    // Runs the request rules, using the public holidays and company days off in the request's years
    // and the configurable rules (e.g. the notice period).
    private async Task<RequestCheck> RunRulesAsync(string account, DateOnly from, DateOnly to,
        List<WorkSchedule> schedules, List<Balance> balances, DateOnly today)
    {
        // A request is at most 1 year long (RequestRules), so 2 calendar years are enough.
        var daysOff = new List<DateOnly>();
        for (var year = from.Year; year <= to.Year && year <= from.Year + 1; year++)
            daysOff.AddRange((await calendar.GetDaysOffAsync(year)).Select(d => d.Date));

        return RequestRules.Check(account, from, to, schedules, daysOff, balances, await rules.GetAllAsync(), today);
    }

    // The balances after the hours are taken.
    private static List<Balance> Subtract(List<Balance> balances, string account, List<HoursTaken> taken) => balances
        .Select(b =>
        {
            var hours = taken.Where(t => b.Account == account && t.PeriodStart == b.PeriodStart).Sum(t => t.Hours);
            return new Balance(b.Account, b.PeriodStart, b.UsableFrom, b.Expires, b.Earned, b.Used + hours, b.Remaining - hours);
        })
        .ToList();

    private async Task<List<NamedRequest>> WithNamesAsync(List<HolidayRequest> list)
    {
        var names = (await employees.GetAllAsync()).ToDictionary(e => e.UserId, e => e.Name);
        return list.Select(r => new NamedRequest(r, names[r.UserId])).ToList();
    }
}
