using Business;

public static class LiabilityEndpoints
{
    public static void MapLiabilityEndpoints(this WebApplication app)
    {
        // Only accounting and admins may see what the holiday is worth.
        var liability = app.MapGroup("/api/liability")
            .RequireAuthorization(policy => policy.RequireRole(Roles.Accounting, Roles.Admin));

        liability.MapGet("", async (LiabilityService service, TimeProvider clock) =>
            {
                var employees = (await service.GetAllAsync(clock.Today()))
                    .Select(e => new EmployeeLiabilityResponse(
                        e.Employee.UserId, e.Employee.Name, e.Weeks1To5, e.Supplement, e.Week6, e.Total))
                    .ToList();
                return new LiabilityResponse(employees, employees.Sum(e => e.Total));
            })
            .Produces<LiabilityResponse>();
    }
}

// DKK. Total is the whole company.
public record LiabilityResponse(List<EmployeeLiabilityResponse> Employees, decimal Total);

// DKK for one employee: holiday pay for weeks 1–5, the supplement and week 6.
public record EmployeeLiabilityResponse(Guid UserId, string Name, decimal Weeks1To5, decimal Supplement, decimal Week6, decimal Total);
