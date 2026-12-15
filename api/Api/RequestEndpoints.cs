using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Business;

// Holiday requests: employees ask for time off, accounting approves or rejects.
// Also the holiday overview (everyone's holiday in a month).
public static class RequestEndpoints
{
    public static void MapRequestEndpoints(this WebApplication app)
    {
        var requests = app.MapGroup("/api/requests");

        // Everyone may check and make their own requests.
        requests.MapPost("/check", async (NewRequest request, RequestService service, ClaimsPrincipal me, TimeProvider clock) =>
            {
                var result = await service.CheckAsync(me.UserId(), request.Account, request.StartDate, request.EndDate, clock.Today());
                if (result is null)
                    return Results.NotFound();

                return Results.Ok(new RequestCheckResponse(
                    result.Check.Hours,
                    result.BalancesAfter.Select(BalanceEndpoints.ToResponse).ToList(),
                    result.Check.Errors,
                    result.Check.Warnings));
            })
            .Produces<RequestCheckResponse>()
            .Produces(StatusCodes.Status404NotFound);

        requests.MapPost("", async (NewRequest request, RequestService service, ClaimsPrincipal me, TimeProvider clock) =>
            {
                var result = await service.CheckAsync(me.UserId(), request.Account, request.StartDate, request.EndDate, clock.Today());
                if (result is null)
                    return Results.NotFound();

                if (result.Check.Errors.Count > 0)
                    return Errors.BadRequest(result.Check.Errors[0]);

                var created = await service.CreateAsync(
                    me.UserId(), request.Account, request.StartDate, request.EndDate, result.Check.Hours);
                return Results.Ok(ToResponse(created));
            })
            .Produces<RequestResponse>()
            .Produces(StatusCodes.Status404NotFound)
            .ProducesValidationProblem();

        requests.MapGet("/mine", async (RequestService service, ClaimsPrincipal me) =>
                (await service.GetMineAsync(me.UserId())).Select(ToResponse))
            .Produces<IEnumerable<RequestResponse>>();

        // Only the employee who made the request may withdraw it.
        requests.MapPost("/{id:guid}/withdraw", async (Guid id, RequestService service, ClaimsPrincipal me) =>
            {
                var request = await service.GetAsync(id);
                if (request is null)
                    return Results.NotFound();

                if (request.UserId != me.UserId())
                    return Results.Forbid();

                var error = await service.WithdrawAsync(id);
                if (error != null)
                    return Errors.BadRequest(error);

                return Results.NoContent();
            })
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .ProducesValidationProblem();

        // Only the employee who made the request may ask to cancel it.
        requests.MapPost("/{id:guid}/cancel", async (Guid id, RequestService service, ClaimsPrincipal me, TimeProvider clock) =>
            {
                var request = await service.GetAsync(id);
                if (request is null)
                    return Results.NotFound();

                if (request.UserId != me.UserId())
                    return Results.Forbid();

                var error = await service.CancelAsync(request, clock.Today());
                if (error != null)
                    return Errors.BadRequest(error);

                return Results.NoContent();
            })
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .ProducesValidationProblem();

        // The holiday overview, for everyone: pending and approved requests with at least one day
        // between "from" and "to", e.g. one month. Only names, dates and status: no hours or comments.
        requests.MapGet("", async (DateOnly from, DateOnly to, RequestService service) =>
                (await service.GetBetweenAsync(from, to)).Select(n => new OverviewResponse(
                    n.Request.UserId, n.Name, n.Request.StartDate, n.Request.EndDate, OverviewStatus(n.Request.Status))))
            .Produces<IEnumerable<OverviewResponse>>();

        // Everyone employed in the period, so the overview also shows who is at work. Only names, like above.
        requests.MapGet("/people", async (DateOnly from, DateOnly to, RequestService service) =>
                (await service.GetPeopleAsync(from, to)).Select(e => new OverviewPerson(e.UserId, e.Name)))
            .Produces<IEnumerable<OverviewPerson>>();

        // Only accounting and admins may use the rest. They decide on new requests and cancellations.
        var accounting = requests.MapGroup("").RequireAuthorization(policy => policy.RequireRole(Roles.Accounting, Roles.Admin));

        accounting.MapGet("/pending", async (RequestService service) =>
                (await service.GetPendingAsync()).Select(ToResponse))
            .Produces<IEnumerable<RequestResponse>>();

        accounting.MapPost("/{id:guid}/approve", async (Guid id, DecisionRequest decision, RequestService service, ClaimsPrincipal me, TimeProvider clock) =>
            {
                var request = await service.GetAsync(id);
                if (request is null)
                    return Results.NotFound();

                var error = await service.ApproveAsync(request, me.UserId(), decision.Comment, clock.Today());
                if (error != null)
                    return Errors.BadRequest(error);

                return Results.NoContent();
            })
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .ProducesValidationProblem();

        accounting.MapPost("/{id:guid}/reject", async (Guid id, DecisionRequest decision, RequestService service, ClaimsPrincipal me) =>
            {
                var request = await service.GetAsync(id);
                if (request is null)
                    return Results.NotFound();

                var error = await service.RejectAsync(request, me.UserId(), decision.Comment);
                if (error != null)
                    return Errors.BadRequest(error);

                return Results.NoContent();
            })
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .ProducesValidationProblem();
    }

    // Holiday waiting to be cancelled is still approved holiday.
    private static string OverviewStatus(string status) =>
        status == RequestStatuses.CancelRequested ? RequestStatuses.Approved : status;

    private static RequestResponse ToResponse(NamedRequest n) => new(
        n.Request.Id, n.Request.UserId, n.Name, n.Request.Account, n.Request.StartDate, n.Request.EndDate,
        n.Request.Hours, n.Request.Status, n.Request.Comment);
}

// A request is for whole days from one account.
public record NewRequest(
    [Required, AllowedValues(HolidayAccounts.Weeks1To5, HolidayAccounts.Week6)] string Account,
    DateOnly StartDate,
    DateOnly EndDate);

// Hours, and the balances if the request is approved. Errors stop the request, warnings don't.
public record RequestCheckResponse(decimal Hours, List<BalanceResponse> BalancesAfter, List<string> Errors, List<string> Warnings);

public record RequestResponse(
    Guid Id, Guid UserId, string Name, string Account, DateOnly StartDate, DateOnly EndDate,
    decimal Hours, string Status, string? Comment);

// One row in the holiday overview.
public record OverviewPerson(Guid UserId, string Name);

// One request in the holiday overview.
public record OverviewResponse(Guid UserId, string Name, DateOnly StartDate, DateOnly EndDate, string Status);

// An optional comment from accounting.
public record DecisionRequest([MaxLength(500)] string? Comment);
