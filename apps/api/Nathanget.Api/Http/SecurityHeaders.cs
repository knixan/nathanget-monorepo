namespace Nathanget.Api.Http;

public static class SecurityHeaders
{
    /// <summary>
    /// Säkerhetsheaders på alla svar (motsvarar Honos <c>secureHeaders()</c>).
    /// API:t serverar bara JSON, så CSP kan vara helt stängd.
    /// </summary>
    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            context.Response.OnStarting(() =>
            {
                var h = context.Response.Headers;
                h["X-Content-Type-Options"] = "nosniff";
                h["X-Frame-Options"] = "DENY";
                h["Referrer-Policy"] = "no-referrer";
                h["Cross-Origin-Opener-Policy"] = "same-origin";
                h["Cross-Origin-Resource-Policy"] = "same-origin";
                // Scalar (bara i Development) behöver skript och stilar.
                if (!context.Request.Path.StartsWithSegments("/scalar"))
                {
                    h["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'";
                }
                return Task.CompletedTask;
            });
            await next(context);
        });
}
