using Data;

namespace Business;

// Demo users and employees, added on startup when SEED_DEMO_DATA=true. All have the password "demo-password".
public class DemoData(
    UserService userService, EmployeeService employeeService, RequestService requestService, IUserRepository users, TimeProvider clock)
{
    public const string Password = "demo-password";

    public async Task AddAsync()
    {
        // Only the first time: the demo users are already there after that.
        if (await users.GetByEmailAsync("accounting@example.com") is not null)
            return;

        var karen = await AddUserAsync("accounting@example.com", Roles.Accounting, "Karen Holm", new DateOnly(2019, 3, 1));
        await employeeService.AddSalaryAsync(karen, new DateOnly(2019, 3, 1), 42000);

        var anna = await AddUserAsync("anna@example.com", Roles.Employee, "Anna Jensen", new DateOnly(2021, 8, 1));
        await employeeService.AddSalaryAsync(anna, new DateOnly(2021, 8, 1), 38000);
        await employeeService.AddSalaryAsync(anna, new DateOnly(2025, 1, 1), 40000);

        // Starts mid-month, full time. Part time (Monday–Thursday, 30 hours) from 2025.
        var bo = await AddUserAsync("bo@example.com", Roles.Employee, "Bo Nielsen", new DateOnly(2024, 2, 15));
        await employeeService.AddSalaryAsync(bo, new DateOnly(2024, 2, 15), 36000);
        await employeeService.AddScheduleAsync(new WorkSchedule
        {
            UserId = bo, StartDate = new DateOnly(2025, 1, 1), Monday = 7.5m, Tuesday = 7.5m, Wednesday = 7.5m, Thursday = 7.5m,
        });
        await employeeService.AddSalaryAsync(bo, new DateOnly(2025, 1, 1), 29000);

        // Requests a few months ahead, so they are always in the future: Anna's is approved, Bo's is pending.
        var today = DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
        var annasWeek = await AddRequestAsync(anna, Monday(today.AddMonths(2)), today);
        await requestService.ApproveAsync(annasWeek, karen, "Enjoy your holiday", today);
        await AddRequestAsync(bo, Monday(today.AddMonths(3)), today);
    }

    // A week of weeks 1–5 holiday, from Monday to Friday.
    private async Task<HolidayRequest> AddRequestAsync(Guid userId, DateOnly monday, DateOnly today)
    {
        var friday = monday.AddDays(4);
        var check = await requestService.CheckAsync(userId, HolidayAccounts.Weeks1To5, monday, friday, today);
        return (await requestService.CreateAsync(userId, HolidayAccounts.Weeks1To5, monday, friday, check!.Check.Hours)).Request;
    }

    // The first Monday on or after the date.
    private static DateOnly Monday(DateOnly date) => date.AddDays(((int)DayOfWeek.Monday - (int)date.DayOfWeek + 7) % 7);

    // Creates the user and the employment details, and returns the user's id.
    private async Task<Guid> AddUserAsync(string email, string role, string name, DateOnly startDate)
    {
        await userService.CreateAsync(email, Password, role);
        var id = (await users.GetByEmailAsync(email))!.Id;
        await employeeService.SaveAsync(id, name, startDate, null);
        return id;
    }
}
