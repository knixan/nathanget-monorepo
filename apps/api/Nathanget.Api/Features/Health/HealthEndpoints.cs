using Nathanget.Api.Data;
using Nathanget.Api.Http;

namespace Nathanget.Api.Features.Health;

public static class HealthEndpoints
{
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        // Svarar ok bara om databasen går att nå (som SELECT 1 i Hono).
        app.MapGet("/health", async (AppDbContext db, CancellationToken ct) =>
                await db.Database.CanConnectAsync(ct)
                    ? Results.Ok(new { status = "ok" })
                    : Results.Json(
                        new ErrorResponse("Databasen svarar inte"),
                        statusCode: StatusCodes.Status503ServiceUnavailable))
            .WithName("Health")
            .WithSummary("Kontrollerar att API:t och databasen svarar");

        return app;
    }
}
