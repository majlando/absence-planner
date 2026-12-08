using Data;

namespace Business;

// A user and their employment details. Employee is null if none are registered.
public record UserWithEmployee(User User, Employee? Employee);

// The methods that change data return an error message, or null when everything went well.
public class EmployeeService(IEmployeeRepository employees, IUserRepository users, IHolidayEntryRepository entries)
{
    // All users, so accounting can also see who has no employment details yet.
    public async Task<List<UserWithEmployee>> GetAllAsync()
    {
        var all = await employees.GetAllAsync();
        return (await users.GetAllAsync())
            .Select(u => new UserWithEmployee(u, all.FirstOrDefault(e => e.UserId == u.Id)))
            .ToList();
    }

    public Task<Employee?> GetAsync(Guid userId) => employees.GetAsync(userId);

    public Task<List<WorkSchedule>> GetSchedulesAsync(Guid userId) => employees.GetSchedulesAsync(userId);

    public Task<List<Salary>> GetSalariesAsync(Guid userId) => employees.GetSalariesAsync(userId);

    // Adds or changes the employment details. A new employee gets the default work schedule.
    public async Task<string?> SaveAsync(Guid userId, string name, DateOnly startDate, DateOnly? endDate)
    {
        if (await users.GetByIdAsync(userId) is null)
            return "The user doesn't exist";

        if (endDate < startDate)
            return "The end date must be after the start date";

        var employee = await employees.GetAsync(userId);
        if (employee is null)
        {
            await employees.AddAsync(new Employee { UserId = userId, Name = name, StartDate = startDate, EndDate = endDate });
            await employees.AddScheduleAsync(DefaultSchedule(userId, startDate));
            return null;
        }

        // New dates change the holiday earned, so it is calculated again from the earliest changed date.
        var changedFrom = Earliest(
            startDate != employee.StartDate ? Earliest(startDate, employee.StartDate) : null,
            endDate != employee.EndDate ? Earliest(endDate, employee.EndDate) : null);

        employee.Name = name;
        employee.StartDate = startDate;
        employee.EndDate = endDate;
        await employees.UpdateAsync(employee);
        if (changedFrom is { } from)
            await entries.DeleteEarnedFromAsync(userId, FirstOfMonth(from));
        return null;
    }

    public async Task<string?> AddScheduleAsync(WorkSchedule schedule)
    {
        if (await employees.GetAsync(schedule.UserId) is null)
            return "The user has no employment details";

        if ((await employees.GetSchedulesAsync(schedule.UserId)).Any(s => s.StartDate == schedule.StartDate))
            return "There is already a schedule with this start date";

        schedule.Id = Guid.NewGuid();
        await employees.AddScheduleAsync(schedule);

        // A schedule can start in the past, so the holiday earned from then is calculated again.
        await entries.DeleteEarnedFromAsync(schedule.UserId, FirstOfMonth(schedule.StartDate));
        return null;
    }

    public async Task<string?> AddSalaryAsync(Guid userId, DateOnly startDate, decimal monthly)
    {
        if (await employees.GetAsync(userId) is null)
            return "The user has no employment details";

        if ((await employees.GetSalariesAsync(userId)).Any(s => s.StartDate == startDate))
            return "There is already a salary with this start date";

        await employees.AddSalaryAsync(new Salary { Id = Guid.NewGuid(), UserId = userId, StartDate = startDate, Monthly = monthly });
        return null;
    }

    // The earlier of two dates. null counts as "no date".
    private static DateOnly? Earliest(DateOnly? a, DateOnly? b) => a is null ? b : b is null ? a : a < b ? a : b;

    private static DateOnly FirstOfMonth(DateOnly date) => new(date.Year, date.Month, 1);

    // Business Esbjerg's normal week: Monday–Thursday 7.5 hours, Friday 7 hours (37 hours).
    public static WorkSchedule DefaultSchedule(Guid userId, DateOnly startDate) => new()
    {
        Id = Guid.NewGuid(),
        UserId = userId,
        StartDate = startDate,
        Monday = 7.5m,
        Tuesday = 7.5m,
        Wednesday = 7.5m,
        Thursday = 7.5m,
        Friday = 7m,
    };
}
