using Microsoft.Extensions.DependencyInjection;

namespace Data;

// Registers the database connection and all repositories for dependency injection.
public static class DependencyInjection
{
    public static IServiceCollection AddData(this IServiceCollection services, string connectionString) => services
        .AddScoped(_ => new AppDataConnection(connectionString))
        .AddScoped<IHealthRepository, HealthRepository>()
        .AddScoped<IUserRepository, UserRepository>()
        .AddScoped<IRuleRepository, RuleRepository>()
        .AddScoped<ICompanyDayRepository, CompanyDayRepository>()
        .AddScoped<IEmployeeRepository, EmployeeRepository>()
        .AddScoped<IHolidayEntryRepository, HolidayEntryRepository>()
        .AddScoped<IHolidayRequestRepository, HolidayRequestRepository>()
        .AddScoped<ITransferRequestRepository, TransferRequestRepository>();
}
