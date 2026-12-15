using Data;

namespace Business;

// A user and their employment details. Employee is null if none are registered.
public record UserWithEmployee(User User, Employee? Employee);

// Employment details and work schedules.
// The methods that change data return an error message, or null when everything went well.
public class EmployeeService(IEmployeeRepository employees, IUserRepository users, IHolidayEntryRepository entries)
{
    // All employee logins, so accounting can also see who has no employment details yet.
    // The accountant and system owner logins are left out: their own holiday is on their employee login.
    public async Task<List<UserWithEmployee>> GetAllAsync()
    {
        var all = await employees.GetAllAsync();
        return (await users.GetAllAsync())
            .Where(u => u.Role == Roles.Employee)
            .Select(u => new UserWithEmployee(u, all.FirstOrDefault(e => e.UserId == u.Id)))
            .ToList();
    }

    public Task<Employee?> GetAsync(Guid userId) => employees.GetAsync(userId);

    public Task<List<WorkSchedule>> GetSchedulesAsync(Guid userId) => employees.GetSchedulesAsync(userId);

    // Adds or changes the employment details. A new employee gets the default work schedule.
    public async Task<string?> SaveAsync(Guid userId, string name, DateOnly startDate, DateOnly? endDate)
    {
        if (await users.GetByIdAsync(userId) is null)
            return "The user doesn't exist";

        if (endDate < startDate)
            return "The end date can't be before the start date";

        var employee = await employees.GetAsync(userId);
        if (employee is null)
        {
            await employees.AddAsync(new Employee { UserId = userId, Name = name, StartDate = startDate, EndDate = endDate });
            await employees.AddScheduleAsync(DefaultSchedule(userId, startDate));
            return null;
        }

        // New dates change the holiday earned, so all of it is recalculated.
        var datesChanged = startDate != employee.StartDate || endDate != employee.EndDate;

        employee.Name = name;
        employee.StartDate = startDate;
        employee.EndDate = endDate;
        await employees.UpdateAsync(employee);
        if (datesChanged)
            await entries.DeleteEarnedFromAsync(userId, DateOnly.MinValue);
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

        // A schedule can start in the past, so the holiday earned from then on is recalculated.
        await entries.DeleteEarnedFromAsync(schedule.UserId, FirstOfMonth(schedule.StartDate));
        return null;
    }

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
