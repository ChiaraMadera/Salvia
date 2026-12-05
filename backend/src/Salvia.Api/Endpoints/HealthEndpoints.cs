using Salvia.Application.Abstractions;

namespace Salvia.Api.Endpoints;

public static class HealthEndpoints
{
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/health", async (
            IDatabaseHealthChecker databaseHealthChecker,
            CancellationToken ct) =>
        {
            bool isDatabaseHealthy = await databaseHealthChecker.CanConnectAsync(ct);

            if (!isDatabaseHealthy)
            {
                return Results.Json(
                    new HealthStatusResponse("Unhealthy", "Unhealthy"),
                    statusCode: StatusCodes.Status503ServiceUnavailable);
            }

            return Results.Ok(new HealthStatusResponse("Healthy", "Healthy"));
        })
        .WithName("GetHealth")
        .AllowAnonymous();

        return endpoints;
    }

    private sealed record HealthStatusResponse(string Status, string Database);
}
