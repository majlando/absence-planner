using Data;

public static class HealthEndpoints
{
    public static void MapHealthEndpoints(this WebApplication app)
    {
        // Tells if the API can reach the database. Open to everyone.
        // No business rules here, so the endpoint asks the repository directly.
        app.MapGet("/api/health", async (IHealthRepository health) =>
            {
                var response = new HealthResponse(await health.CanConnectAsync());
                return response.Database
                    ? Results.Ok(response)
                    : Results.Json(response, statusCode: StatusCodes.Status503ServiceUnavailable);
            })
            .Produces<HealthResponse>()
            .Produces<HealthResponse>(StatusCodes.Status503ServiceUnavailable)
            .AllowAnonymous();
    }
}

public record HealthResponse(bool Database);
