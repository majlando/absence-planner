using Data;
using Microsoft.Extensions.DependencyInjection;

namespace Business;

public static class DependencyInjection
{
    public static IServiceCollection AddBusiness(this IServiceCollection services, string connectionString) => services
        .AddData(connectionString)
        .AddScoped<UserService>()
        .AddScoped<RuleService>()
        .AddScoped<CalendarService>()
        .AddScoped<EmployeeService>()
        .AddScoped<BalanceService>()
        .AddScoped<RequestService>()
        .AddScoped<LiabilityService>()
        .AddScoped<DemoData>();
}
