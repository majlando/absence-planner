using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Business;
using Data;

// Employment details and work schedules. Accounting registers and updates them.
public static class EmployeeEndpoints
{
    public static void MapEmployeeEndpoints(this WebApplication app)
    {
        var employees = app.MapGroup("/api/employees");

        // Accounting and admins may see anyone's details. Others may only see their own.
        employees.MapGet("/{userId:guid}", async (Guid userId, EmployeeService service, ClaimsPrincipal me) =>
            {
                if (!me.IsInRole(Roles.Accounting) && !me.IsInRole(Roles.Admin) && me.UserId() != userId)
                    return Results.Forbid();

                var employee = await service.GetAsync(userId);
                if (employee is null)
                    return Results.NotFound();

                var schedules = (await service.GetSchedulesAsync(userId)).Select(s => new ScheduleResponse(
                    s.StartDate, s.Monday, s.Tuesday, s.Wednesday, s.Thursday, s.Friday));
                return Results.Ok(new EmployeeDetailsResponse(
                    userId, employee.Name, employee.StartDate, employee.EndDate, schedules.ToList()));
            })
            .Produces<EmployeeDetailsResponse>()
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);

        // Only accounting and admins may use the rest.
        var accounting = employees.MapGroup("").RequireAuthorization(policy => policy.RequireRole(Roles.Accounting, Roles.Admin));

        // All employee logins. Name and dates are empty for users without employment details.
        accounting.MapGet("", async (EmployeeService service) =>
                (await service.GetAllAsync()).Select(u => new EmployeeResponse(
                    u.User.Id, u.User.Email, u.Employee?.Name, u.Employee?.StartDate, u.Employee?.EndDate)))
            .Produces<IEnumerable<EmployeeResponse>>();

        // Adds or changes a user's employment details.
        accounting.MapPut("/{userId:guid}", async (Guid userId, EmployeeRequest request, EmployeeService service, ClaimsPrincipal me) =>
            {
                if (userId == me.UserId())
                    return Errors.BadRequest(Errors.NotYourOwn);

                var error = await service.SaveAsync(userId, request.Name, request.StartDate, request.EndDate);
                if (error != null)
                    return Errors.BadRequest(error);

                return Results.NoContent();
            })
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem();

        accounting.MapPost("/{userId:guid}/schedules", async (Guid userId, ScheduleRequest request, EmployeeService service, ClaimsPrincipal me) =>
            {
                if (userId == me.UserId())
                    return Errors.BadRequest(Errors.NotYourOwn);

                var error = await service.AddScheduleAsync(new WorkSchedule
                {
                    UserId = userId,
                    StartDate = request.StartDate,
                    Monday = request.Monday,
                    Tuesday = request.Tuesday,
                    Wednesday = request.Wednesday,
                    Thursday = request.Thursday,
                    Friday = request.Friday,
                });
                if (error != null)
                    return Errors.BadRequest(error);

                return Results.NoContent();
            })
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem();
    }
}

public record EmployeeResponse(Guid UserId, string Email, string? Name, DateOnly? StartDate, DateOnly? EndDate);

public record EmployeeDetailsResponse(
    Guid UserId, string Name, DateOnly StartDate, DateOnly? EndDate, List<ScheduleResponse> Schedules);

public record ScheduleResponse(
    DateOnly StartDate, decimal Monday, decimal Tuesday, decimal Wednesday, decimal Thursday, decimal Friday);

public record EmployeeRequest([Required] string Name, DateOnly StartDate, DateOnly? EndDate);

// Hours per weekday (Monday–Friday), 0 to 24.
public record ScheduleRequest(
    DateOnly StartDate,
    [Range(0, 24)] decimal Monday,
    [Range(0, 24)] decimal Tuesday,
    [Range(0, 24)] decimal Wednesday,
    [Range(0, 24)] decimal Thursday,
    [Range(0, 24)] decimal Friday);
