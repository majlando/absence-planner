using System.ComponentModel.DataAnnotations;
using Business;

// Public holidays and company days off. Everyone can read them; admins can also add and remove company days.
public static class CalendarEndpoints
{
    public static void MapCalendarEndpoints(this WebApplication app)
    {
        var calendar = app.MapGroup("/api/calendar");

        // All days off in a year. Everyone who is logged in may see them.
        calendar.MapGet("/{year:int}", async (int year, CalendarService service) =>
            {
                if (year < CalendarService.FirstYear || year > CalendarService.LastYear)
                    return Errors.BadRequest(CalendarService.YearError);

                var days = await service.GetDaysOffAsync(year);
                return Results.Ok(days.Select(d => new DayOffResponse(d.Date, d.Name, d.CompanyDayId)));
            })
            .Produces<IEnumerable<DayOffResponse>>()
            .ProducesValidationProblem();

        // Only admins may add and remove company days off.
        var companyDays = calendar.MapGroup("/company-days").RequireAuthorization(policy => policy.RequireRole(Roles.Admin));

        companyDays.MapPost("", async (CompanyDayRequest request, CalendarService service) =>
            {
                var error = await service.AddCompanyDayAsync(request.Date, request.Name);
                if (error != null)
                    return Errors.BadRequest(error);

                return Results.NoContent();
            })
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem();

        companyDays.MapDelete("/{id:guid}", async (Guid id, CalendarService service) =>
            {
                var removed = await service.RemoveCompanyDayAsync(id);
                if (!removed)
                    return Results.NotFound();

                return Results.NoContent();
            })
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound);
    }
}

// CompanyDayId is null for public holidays.
public record DayOffResponse(DateOnly Date, string Name, Guid? CompanyDayId);

public record CompanyDayRequest(DateOnly Date, [Required] string Name);
