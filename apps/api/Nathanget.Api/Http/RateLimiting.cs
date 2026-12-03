using System.Threading.RateLimiting;

namespace Nathanget.Api.Http;

public static class RateLimiting
{
    /// <summary>
    /// Policy för vanliga API-endpoints: 120 anrop/minut per IP (som apiLimiter i Hono).
    /// Används med <c>.RequireRateLimiting(RateLimiting.Api)</c> på varje ny endpoint-grupp.
    /// </summary>
    public const string Api = "api";

    public static IServiceCollection AddApiRateLimiting(this IServiceCollection services) =>
        services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            o.OnRejected = (ctx, ct) =>
                new ValueTask(ctx.HttpContext.Response.WriteAsJsonAsync(
                    new ErrorResponse("För många förfrågningar – försök igen om en stund"), ct));

            // OBS: bakom en proxy (t.ex. i produktion) måste ForwardedHeaders konfigureras,
            // annars delar alla användare proxyns IP.
            o.AddPolicy(Api, ctx => RateLimitPartition.GetFixedWindowLimiter(
                ctx.Connection.RemoteIpAddress?.ToString() ?? "okänd",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 120,
                    Window = TimeSpan.FromMinutes(1),
                }));
        });
}
