using System.Threading.RateLimiting;

namespace Nathanget.Api.Http;

public static class RateLimiting
{
    /// <summary>
    /// Policy för vanliga API-endpoints: 120 anrop/minut per IP (som apiLimiter i Hono).
    /// Används med <c>.RequireRateLimiting(RateLimiting.Api)</c> på varje ny endpoint-grupp.
    /// </summary>
    public const string Api = "api";

    /// <summary>
    /// Policy för inloggning, registrering och mejl: 20 anrop/minut per IP. Inte lägre,
    /// eftersom en hel skolklass kan dela samma IP.
    /// </summary>
    public const string Auth = "auth";

    public static IServiceCollection AddApiRateLimiting(this IServiceCollection services) =>
        services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            o.OnRejected = (ctx, ct) =>
                new ValueTask(ctx.HttpContext.Response.WriteAsJsonAsync(
                    new ErrorResponse("För många förfrågningar – försök igen om en stund"), ct));

            // OBS: bakom en proxy (t.ex. i produktion) måste ForwardedHeaders konfigureras,
            // annars delar alla användare proxyns IP.
            o.AddPolicy(Api, ctx => PerIp(ctx, permitsPerMinute: 120));
            o.AddPolicy(Auth, ctx => PerIp(ctx, permitsPerMinute: 20));
        });

    private static RateLimitPartition<string> PerIp(HttpContext ctx, int permitsPerMinute) =>
        RateLimitPartition.GetFixedWindowLimiter(
            ctx.Connection.RemoteIpAddress?.ToString() ?? "okänd",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitsPerMinute,
                Window = TimeSpan.FromMinutes(1),
            });
}
