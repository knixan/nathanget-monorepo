namespace Nathanget.Api.Http;

/// <summary>
/// Felsvar i samma form som Hono-backenden – <c>{ "error": "…" }</c> – så att
/// webbens och mobilens API-klienter fungerar utan ändring.
/// </summary>
public sealed record ErrorResponse(string Error);
