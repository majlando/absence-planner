using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Business;

// Holiday balances: how much holiday each employee has earned, used and has left.
public static class BalanceEndpoints
{
    public static void MapBalanceEndpoints(this WebApplication app)
    {
        var balances = app.MapGroup("/api/balances");

        // Accounting and admins may see anyone's balances. Others may only see their own.
        balances.MapGet("/{userId:guid}", async (Guid userId, BalanceService service, ClaimsPrincipal me, TimeProvider clock) =>
            {
                if (!me.IsInRole(Roles.Accounting) && !me.IsInRole(Roles.Admin) && me.UserId() != userId)
                    return Results.Forbid();

                var list = await service.GetAsync(userId, clock.Today());
                if (list == null)
                    return Results.NotFound();

                return Results.Ok(list.Select(ToResponse));
            })
            .Produces<IEnumerable<BalanceResponse>>()
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);

        // Only accounting and admins may use the rest.
        var accounting = balances.MapGroup("").RequireAuthorization(policy => policy.RequireRole(Roles.Accounting, Roles.Admin));

        accounting.MapGet("", async (BalanceService service, TimeProvider clock) =>
                (await service.GetAllAsync(clock.Today())).Select(e => new EmployeeBalancesResponse(
                    e.Employee.UserId, e.Employee.Name, e.Balances.Select(ToResponse).ToList())))
            .Produces<IEnumerable<EmployeeBalancesResponse>>();

        accounting.MapPost("/{userId:guid}/entries", async (Guid userId, EntryRequest request, BalanceService service, ClaimsPrincipal me) =>
            {
                if (userId == me.UserId())
                    return Errors.BadRequest(Errors.NotYourOwn);

                var error = await service.AddEntryAsync(userId, request.Account, request.Type, request.Date, request.Hours);
                if (error != null)
                    return Errors.BadRequest(error);

                return Results.NoContent();
            })
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem();
    }

    public static BalanceResponse ToResponse(Balance b) =>
        new(b.Account, b.PeriodStart, b.UsableFrom, b.Expires, b.Earned, b.Used, b.Remaining);
}

// All values are in hours. Earned includes the opening balance, corrections and transfers.
public record BalanceResponse(
    string Account, DateOnly PeriodStart, DateOnly UsableFrom, DateOnly Expires,
    decimal Earned, decimal Used, decimal Remaining);

public record EmployeeBalancesResponse(Guid UserId, string Name, List<BalanceResponse> Balances);

// An opening balance or a correction in hours. Negative hours remove holiday.
public record EntryRequest(
    [Required, AllowedValues(HolidayAccounts.Weeks1To5, HolidayAccounts.Week6)] string Account,
    [Required, AllowedValues(EntryTypes.Opening, EntryTypes.Correction)] string Type,
    DateOnly Date,
    [Range(-1000, 1000)] decimal Hours);
