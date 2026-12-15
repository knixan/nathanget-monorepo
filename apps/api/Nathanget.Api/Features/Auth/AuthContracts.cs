namespace Nathanget.Api.Features.Auth;

// Saknas ett fält som inte är nullable svarar servern 400 "Ogiltig förfrågan" (se Program.cs).
// Gränserna kontrolleras i Rules/ och beskrivs för klienterna i Http/OpenApiContract.cs.

/// <param name="BirthDate">YYYY-MM-DD.</param>
/// <param name="SexAssignedAtBirth">"tjej" eller "kille".</param>
public sealed record RegisterRequest(
    string Username,
    string Email,
    string Password,
    string BirthDate,
    string SexAssignedAtBirth,
    bool AcceptTerms,
    string? FirstName = null);

/// <param name="Identifier">E-post eller smeknamn.</param>
public sealed record LoginRequest(string Identifier, string Password);

public sealed record RefreshTokenRequest(string RefreshToken);

/// <param name="Token">Från länken i mejlet. Visar att man äger adressen.</param>
/// <param name="Password">Från registreringen. Visar att det var man själv som registrerade sig.</param>
/// <param name="Username">Bara om smeknamnet från registreringen hann bli upptaget (409).</param>
public sealed record VerifyEmailRequest(string Token, string Password, string? Username = null);

public sealed record ResendVerificationRequest(string Email);

/// <summary>Den inloggade användaren – det klienten behöver för att visa vem som är inloggad.</summary>
/// <param name="Username">Smeknamnet med gemener (används i adresser).</param>
/// <param name="DisplayUsername">Smeknamnet som användaren skrev det.</param>
public sealed record SessionResponse(Guid Id, string Username, string DisplayUsername, string? FirstName);
