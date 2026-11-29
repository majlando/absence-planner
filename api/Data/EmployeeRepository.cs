using LinqToDB;
using LinqToDB.Async;

namespace Data;

// Employees, their work schedules and their salaries.
public interface IEmployeeRepository
{
    Task<List<Employee>> GetAllAsync();
    Task<Employee?> GetAsync(Guid userId);
    Task AddAsync(Employee employee);
    Task UpdateAsync(Employee employee);
    Task<List<WorkSchedule>> GetSchedulesAsync(Guid userId);
    Task AddScheduleAsync(WorkSchedule schedule);
    Task<List<Salary>> GetSalariesAsync(Guid userId);
    Task AddSalaryAsync(Salary salary);
}

public class EmployeeRepository(AppDataConnection db) : IEmployeeRepository
{
    public Task<List<Employee>> GetAllAsync() => db.GetTable<Employee>().ToListAsync();

    public Task<Employee?> GetAsync(Guid userId) =>
        db.GetTable<Employee>().FirstOrDefaultAsync(e => e.UserId == userId);

    public Task AddAsync(Employee employee) => db.InsertAsync(employee);

    public Task UpdateAsync(Employee employee) => db.UpdateAsync(employee);

    public Task<List<WorkSchedule>> GetSchedulesAsync(Guid userId) =>
        db.GetTable<WorkSchedule>().Where(s => s.UserId == userId).OrderBy(s => s.StartDate).ToListAsync();

    public Task AddScheduleAsync(WorkSchedule schedule) => db.InsertAsync(schedule);

    public Task<List<Salary>> GetSalariesAsync(Guid userId) =>
        db.GetTable<Salary>().Where(s => s.UserId == userId).OrderBy(s => s.StartDate).ToListAsync();

    public Task AddSalaryAsync(Salary salary) => db.InsertAsync(salary);
}
