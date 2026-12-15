using Data;
using Microsoft.Extensions.DependencyInjection;

namespace Business;

// Registers the Data layer and all business services for dependency injection.
public static class DependencyInjection
{
    public static IServiceCollection AddBusiness(this IServiceCollection services, string connectionString) => services
        .AddData(connectionString)
        .AddSingleton<LoginLimit>()
        .AddScoped<UserService>()
        .AddScoped<RuleService>()
        .AddScoped<CalendarService>()
        .AddScoped<EmployeeService>()
        .AddScoped<BalanceService>()
        .AddScoped<RequestService>()
        .AddScoped<TransferService>()
        .AddScoped<DemoData>();
}
