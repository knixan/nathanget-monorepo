using Microsoft.AspNetCore.Diagnostics;

namespace Nathanget.Api.Http;

/// <summary>
/// Fångar alla oväntade fel. Detaljerna loggas på servern; klienten får bara
/// "Något gick fel" – aldrig ex.Message (kan innehålla SQL, tabellnamn o.d.).
/// </summary>
public sealed class GenericExceptionHandler(ILogger<GenericExceptionHandler> logger) : IExceptionHandler
{
    public const string Message = "Något gick fel";

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        // Trasig JSON, fel Content-Type eller för stor body: klientens fel, inte vårt.
        if (exception is BadHttpRequestException badRequest)
        {
            httpContext.Response.StatusCode = badRequest.StatusCode;
            await httpContext.Response.WriteAsJsonAsync(
                new ErrorResponse(badRequest.StatusCode == StatusCodes.Status413PayloadTooLarge
                    ? "För stor förfrågan"
                    : "Ogiltig förfrågan"),
                cancellationToken);
            return true;
        }

        logger.LogError(
            exception,
            "Ohanterat fel i {Method} {Path}",
            httpContext.Request.Method,
            httpContext.Request.Path);

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await httpContext.Response.WriteAsJsonAsync(new ErrorResponse(Message), cancellationToken);
        return true;
    }
}
