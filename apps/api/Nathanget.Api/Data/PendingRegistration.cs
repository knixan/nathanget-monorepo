namespace Nathanget.Api.Data;

/// <summary>
/// En registrering som väntar på att e-postadressen bekräftas. Kontot (<see cref="AppUser"/>)
/// skapas först då, så att en adress aldrig kan låsas eller tas över av någon som inte äger den.
/// </summary>
/// <remarks>
/// En rad per adress. En ny registrering ersätter alla uppgifter men behåller <see cref="Id"/>,
/// så att en länk som redan har skickats fortsätter att gälla – med det senaste lösenordet.
/// Raden raderas när kontot skapas, eller efter <c>UserLimits.PendingRegistrationDays</c>.
/// </remarks>
public sealed class PendingRegistration
{
    public required Guid Id { get; set; }

    /// <summary>Med gemener (<c>RegistrationRules.NormalizeEmail</c>). Unik.</summary>
    public required string Email { get; set; }

    /// <summary>Inte reserverat: den som bekräftar först får smeknamnet.</summary>
    public required string Username { get; set; }

    public string? FirstName { get; set; }
    public required DateOnly BirthDate { get; set; }
    public required string SexAssignedAtBirth { get; set; }
    public required string PasswordHash { get; set; }

    /// <summary>Senaste registreringen. Det är också då villkoren godkändes.</summary>
    public required DateTimeOffset CreatedAt { get; set; }

    /// <summary>Senaste bekräftelsemejlet, så att ingen kan fylla någon annans inkorg.</summary>
    public DateTimeOffset? EmailSentAt { get; set; }
}
