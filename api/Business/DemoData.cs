using Data;

namespace Business;

// Demo users and employees, added on startup when SEED_DEMO_DATA=true. All get the password DEMO_PASSWORD from .env.
//
// Like at Business Esbjerg (docs/case.md): every person logs in as an employee with their own email.
// There is one accountant login and one system owner login (the admin from .env), separate from the
// person's own login. Mette Hansen is the accountant, and Lars Nielsen is the system owner.
public class DemoData(
    UserService userService, EmployeeService employeeService, RequestService requestService, TransferService transferService,
    IUserRepository users, TimeProvider clock)
{
    public const string AccountingEmail = "accounting@businessesbjerg.com";

    public async Task AddAsync(string password)
    {
        // Only runs once: after that, the demo users already exist.
        if (await users.GetByEmailAsync(AccountingEmail) is not null)
            return;

        // The accountant login. It has no employment details: Mette's holiday is on her own login.
        await userService.CreateAsync(AccountingEmail, password, Roles.Accounting);
        var accounting = (await users.GetByEmailAsync(AccountingEmail))!.Id;

        // Full time for many years.
        var mette = await AddEmployeeAsync("mette@businessesbjerg.com", password, "Mette Hansen", new DateOnly(2018, 4, 1), null);
        var lars = await AddEmployeeAsync("lars@businessesbjerg.com", password, "Lars Nielsen", new DateOnly(2015, 8, 1), null);
        var anne = await AddEmployeeAsync("anne@businessesbjerg.com", password, "Anne Jensen", new DateOnly(2021, 8, 1), null);

        // Starts mid-month, full time. Part time (Monday–Thursday, 30 hours) from 2025.
        var jens = await AddEmployeeAsync("jens@businessesbjerg.com", password, "Jens Pedersen", new DateOnly(2024, 2, 15), null);
        await employeeService.AddScheduleAsync(new WorkSchedule
        {
            UserId = jens, StartDate = new DateOnly(2025, 1, 1), Monday = 7.5m, Tuesday = 7.5m, Wednesday = 7.5m, Thursday = 7.5m,
        });

        // Has left the company: earns no more holiday after the end date.
        await AddEmployeeAsync("peter@businessesbjerg.com", password, "Peter Christensen", new DateOnly(2020, 1, 1), new DateOnly(2026, 6, 30));

        var today = clock.Today();

        // Holiday already taken: 3 weeks last summer and 1 week in the spring before that.
        // That leaves about 1 week (the 5th week) when the holiday year ends on 31 December.
        var summerYear = today.Month >= 8 ? today.Year : today.Year - 1;
        var summer = Monday(new DateOnly(summerYear, 7, 6));
        var spring = Monday(new DateOnly(summerYear, 3, 2));
        foreach (var person in new[] { mette, lars, anne, jens })
        {
            await AddApprovedAsync(person, HolidayAccounts.Weeks1To5, summer, summer.AddDays(18), accounting, today);
            await AddApprovedAsync(person, HolidayAccounts.Weeks1To5, spring, spring.AddDays(4), accounting, today);
        }

        // Requests a few months ahead, so they are always in the future.
        // Anne and Lars are away in the same week (approved). Jens and Mette are waiting for an answer.
        var inTwoMonths = Monday(today.AddMonths(2));
        var inThreeMonths = Monday(today.AddMonths(3));
        await AddApprovedAsync(anne, HolidayAccounts.Weeks1To5, inTwoMonths, inTwoMonths.AddDays(4), accounting, today);
        var larsWeek = await AddApprovedAsync(lars, HolidayAccounts.Weeks1To5, inTwoMonths, inTwoMonths.AddDays(4), accounting, today);
        await AddRequestAsync(jens, HolidayAccounts.Weeks1To5, inThreeMonths, inThreeMonths.AddDays(4), today);
        // Monday to Wednesday only: a full week of week 6 costs 37 hours, a little more than a year earns.
        await AddRequestAsync(mette, HolidayAccounts.Week6, inThreeMonths, inThreeMonths.AddDays(2), today);

        // Lars asks to cancel his approved week.
        if (larsWeek != null)
            await requestService.CancelAsync(larsWeek, today);

        // Jens asks to transfer a day from the last holiday year, or from this one if that has expired.
        var thisYear = HolidayPeriods.Weeks1To5Start(today);
        if (await transferService.AskAsync(jens, thisYear.AddYears(-1), 7.5m, today) != null)
            await transferService.AskAsync(jens, thisYear, 7.5m, today);
    }

    // A holiday request that the accountant login has approved.
    private async Task<HolidayRequest?> AddApprovedAsync(Guid userId, string account, DateOnly from, DateOnly to, Guid accounting, DateOnly today)
    {
        var request = await AddRequestAsync(userId, account, from, to, today);
        if (request != null)
            await requestService.ApproveAsync(request, accounting, null, today);
        return request;
    }

    // A holiday request. Skipped (null) if the rules say no, e.g. not enough holiday left on those days.
    private async Task<HolidayRequest?> AddRequestAsync(Guid userId, string account, DateOnly from, DateOnly to, DateOnly today)
    {
        var check = (await requestService.CheckAsync(userId, account, from, to, today))!.Check;
        if (check.Errors.Count > 0)
            return null;

        return (await requestService.CreateAsync(userId, account, from, to, check.Hours)).Request;
    }

    // The first Monday on or after the date.
    private static DateOnly Monday(DateOnly date) => date.AddDays(((int)DayOfWeek.Monday - (int)date.DayOfWeek + 7) % 7);

    // Creates an employee login and the employment details, and returns the user's id.
    private async Task<Guid> AddEmployeeAsync(string email, string password, string name, DateOnly startDate, DateOnly? endDate)
    {
        await userService.CreateAsync(email, password, Roles.Employee);
        var id = (await users.GetByEmailAsync(email))!.Id;
        await employeeService.SaveAsync(id, name, startDate, endDate);
        return id;
    }
}
