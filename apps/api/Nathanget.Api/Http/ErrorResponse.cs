namespace Nathanget.Api.Http;

/// <summary>
/// Alla felsvar har samma form, <c>{ "error": "…" }</c>, så att webben och mobilen
/// kan visa texten direkt.
/// </summary>
public sealed record ErrorResponse(string Error)
{
    public const string NotLoggedIn = "Inte inloggad";

    public static IResult Result(int status, string message) =>
        Results.Json(new ErrorResponse(message), statusCode: status);
}

public static class ErrorResponseExtensions
{
    /// <summary>
    /// Ger { error } åt felsvar som annars är tomma, till exempel 401 från inloggningen
    /// och 404 för en adress som inte finns. Svar som redan har en text rörs inte.
    /// </summary>
    public static IApplicationBuilder UseErrorResponses(this IApplicationBuilder app) =>
        app.UseStatusCodePages(ctx =>
        {
            var response = ctx.HttpContext.Response;
            var message = response.StatusCode switch
            {
                StatusCodes.Status401Unauthorized => ErrorResponse.NotLoggedIn,
                StatusCodes.Status403Forbidden => "Du har inte behörighet",
                StatusCodes.Status404NotFound => "Finns inte",
                >= 500 => GenericExceptionHandler.Message,
                _ => "Ogiltig förfrågan",
            };
            return response.WriteAsJsonAsync(new ErrorResponse(message), ctx.HttpContext.RequestAborted);
        });

    /// <summary>Dokumenterar felsvar i OpenAPI (alla har samma form).</summary>
    public static RouteHandlerBuilder ProducesErrors(this RouteHandlerBuilder builder, params int[] statusCodes)
    {
        foreach (var status in statusCodes)
        {
            builder.Produces<ErrorResponse>(status);
        }
        return builder;
    }
}
