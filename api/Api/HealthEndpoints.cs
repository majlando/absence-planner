using Data;

// GET /api/health: is the API up, and can it reach the database? Open to everyone.
public static class HealthEndpoints
{
    public static void MapHealthEndpoints(this WebApplication app)
    {
        // No business rules here, so the endpoint asks the repository directly.
        app.MapGet("/api/health", async (IHealthRepository health) =>
            {
                var response = new HealthResponse(await health.CanConnectAsync());
                if (!response.Database)
                    return Results.Json(response, statusCode: StatusCodes.Status503ServiceUnavailable);

                return Results.Ok(response);
            })
            .Produces<HealthResponse>()
            .Produces<HealthResponse>(StatusCodes.Status503ServiceUnavailable)
            .AllowAnonymous();
    }
}

public record HealthResponse(bool Database);
