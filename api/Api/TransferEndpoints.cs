using System.Security.Claims;
using Business;

// Transfer requests: moving holiday hours from one holiday year to the next.
public static class TransferEndpoints
{
    public static void MapTransferEndpoints(this WebApplication app)
    {
        var transfers = app.MapGroup("/api/transfers");

        // Everyone may ask to transfer their own holiday.
        transfers.MapPost("", async (NewTransfer transfer, TransferService service, ClaimsPrincipal me, TimeProvider clock) =>
            {
                var error = await service.AskAsync(me.UserId(), transfer.PeriodStart, transfer.Hours, clock.Today());
                if (error != null)
                    return Errors.BadRequest(error);

                return Results.NoContent();
            })
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem();

        transfers.MapGet("/mine", async (TransferService service, ClaimsPrincipal me) =>
                (await service.GetMineAsync(me.UserId())).Select(ToResponse))
            .Produces<IEnumerable<TransferResponse>>();

        // Only accounting and admins may use the rest.
        var accounting = transfers.MapGroup("").RequireAuthorization(policy => policy.RequireRole(Roles.Accounting, Roles.Admin));

        accounting.MapGet("/pending", async (TransferService service) =>
                (await service.GetPendingAsync()).Select(ToResponse))
            .Produces<IEnumerable<TransferResponse>>();

        accounting.MapPost("/{id:guid}/approve", async (Guid id, DecisionRequest decision, TransferService service, ClaimsPrincipal me, TimeProvider clock) =>
            {
                var transfer = await service.GetAsync(id);
                if (transfer is null)
                    return Results.NotFound();

                var error = await service.ApproveAsync(transfer, me.UserId(), decision.Comment, clock.Today());
                if (error != null)
                    return Errors.BadRequest(error);

                return Results.NoContent();
            })
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .ProducesValidationProblem();

        accounting.MapPost("/{id:guid}/reject", async (Guid id, DecisionRequest decision, TransferService service, ClaimsPrincipal me) =>
            {
                var transfer = await service.GetAsync(id);
                if (transfer is null)
                    return Results.NotFound();

                var error = await service.RejectAsync(transfer, me.UserId(), decision.Comment);
                if (error != null)
                    return Errors.BadRequest(error);

                return Results.NoContent();
            })
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .ProducesValidationProblem();
    }

    private static TransferResponse ToResponse(NamedTransfer n) => new(
        n.Transfer.Id, n.Transfer.UserId, n.Name, n.Transfer.PeriodStart, n.Transfer.Hours, n.Transfer.Status, n.Transfer.Comment);
}

// Hours from a weeks 1–5 holiday year (named by its first day, 1 September) to the next one.
public record NewTransfer(DateOnly PeriodStart, decimal Hours);

public record TransferResponse(
    Guid Id, Guid UserId, string Name, DateOnly PeriodStart, decimal Hours, string Status, string? Comment);
