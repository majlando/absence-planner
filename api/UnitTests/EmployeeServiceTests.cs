using Business;
using Data;

namespace UnitTests;

public class EmployeeServiceTests
{
    private class FakeEmployeeRepository : IEmployeeRepository
    {
        public List<Employee> Employees { get; } = [];
        public List<WorkSchedule> Schedules { get; } = [];
        public List<Salary> Salaries { get; } = [];

        public Task<List<Employee>> GetAllAsync() => Task.FromResult(Employees.ToList());

        public Task<Employee?> GetAsync(Guid userId) => Task.FromResult(Employees.FirstOrDefault(e => e.UserId == userId));

        public Task AddAsync(Employee employee)
        {
            Employees.Add(employee);
            return Task.CompletedTask;
        }

        // The employee in the list is the same object, so it is already changed.
        public Task UpdateAsync(Employee employee) => Task.CompletedTask;

        public Task<List<WorkSchedule>> GetSchedulesAsync(Guid userId) =>
            Task.FromResult(Schedules.Where(s => s.UserId == userId).ToList());

        public Task AddScheduleAsync(WorkSchedule schedule)
        {
            Schedules.Add(schedule);
            return Task.CompletedTask;
        }

        public Task<List<Salary>> GetSalariesAsync(Guid userId) =>
            Task.FromResult(Salaries.Where(s => s.UserId == userId).ToList());

        public Task AddSalaryAsync(Salary salary)
        {
            Salaries.Add(salary);
            return Task.CompletedTask;
        }
    }

    private static readonly Guid AnnaId = Guid.NewGuid();
    private static readonly DateOnly Start = new(2025, 3, 1);

    private readonly FakeEmployeeRepository _employees = new();
    private readonly FakeUserRepository _users = new();
    private EmployeeService Service => new(_employees, _users);

    public EmployeeServiceTests() => _users.Users.Add(new User { Id = AnnaId, Email = "anna@example.com", Role = Roles.Employee });

    [Fact]
    public async Task A_new_employee_gets_the_default_schedule_of_37_hours()
    {
        await Service.SaveAsync(AnnaId, "Anna Jensen", Start, null);

        var schedule = Assert.Single(_employees.Schedules);
        Assert.Equal(Start, schedule.StartDate);
        Assert.Equal(37m, schedule.Monday + schedule.Tuesday + schedule.Wednesday + schedule.Thursday + schedule.Friday);
        Assert.Equal(7m, schedule.Friday);
    }

    [Fact]
    public async Task Saving_again_changes_the_details_but_keeps_one_schedule()
    {
        await Service.SaveAsync(AnnaId, "Anna Jensen", Start, null);

        var error = await Service.SaveAsync(AnnaId, "Anna Holm", Start, new DateOnly(2026, 6, 30));

        Assert.Null(error);
        Assert.Equal("Anna Holm", Assert.Single(_employees.Employees).Name);
        Assert.Single(_employees.Schedules);
    }

    [Fact]
    public async Task End_date_before_start_date_gives_an_error()
    {
        var error = await Service.SaveAsync(AnnaId, "Anna Jensen", Start, Start.AddDays(-1));

        Assert.NotNull(error);
        Assert.Empty(_employees.Employees);
    }

    [Fact]
    public async Task Unknown_user_gives_an_error()
    {
        var error = await Service.SaveAsync(Guid.NewGuid(), "Nobody", Start, null);

        Assert.NotNull(error);
    }

    [Fact]
    public async Task Salary_for_a_user_without_employment_gives_an_error()
    {
        var error = await Service.AddSalaryAsync(AnnaId, Start, 40000);

        Assert.NotNull(error);
        Assert.Empty(_employees.Salaries);
    }

    [Fact]
    public async Task Two_salaries_with_the_same_start_date_give_an_error()
    {
        await Service.SaveAsync(AnnaId, "Anna Jensen", Start, null);
        await Service.AddSalaryAsync(AnnaId, Start, 40000);

        var error = await Service.AddSalaryAsync(AnnaId, Start, 41000);

        Assert.NotNull(error);
        Assert.Single(_employees.Salaries);
    }

    [Fact]
    public async Task A_schedule_with_the_same_start_date_as_the_default_gives_an_error()
    {
        await Service.SaveAsync(AnnaId, "Anna Jensen", Start, null);

        var error = await Service.AddScheduleAsync(new WorkSchedule { UserId = AnnaId, StartDate = Start, Monday = 7.5m });

        Assert.NotNull(error);
    }
}
