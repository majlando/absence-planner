using LinqToDB;
using LinqToDB.Async;

namespace Data;

// Employees and their work schedules.
public interface IEmployeeRepository
{
    Task<List<Employee>> GetAllAsync();
    Task<Employee?> GetAsync(Guid userId);
    Task AddAsync(Employee employee);
    Task UpdateAsync(Employee employee);
    Task<List<WorkSchedule>> GetSchedulesAsync(Guid userId);
    Task AddScheduleAsync(WorkSchedule schedule);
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
}
