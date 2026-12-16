using Microsoft.AspNetCore.Identity;

namespace Nathanget.Api.Data;

/// <summary>
/// En användare med bekräftad e-post (innan dess: <see cref="PendingRegistration"/>). Innehåller hemligheter (PasswordHash, SecurityStamp) och privata uppgifter
/// (e-post, födelsedatum, kön vid födseln) – returnera därför aldrig entiteten från en
/// endpoint, utan projicera till en DTO.
/// </summary>
/// <remarks>
/// <c>UserName</c> sparas som användaren skrev det. <c>NormalizedUserName</c> är unikt, så
/// "Kalle" och "kalle" kan inte båda finnas.
/// </remarks>
public sealed class AppUser : IdentityUser<Guid>
{
    /// <summary>Frivilligt. Inget efternamn samlas in.</summary>
    public string? FirstName { get; set; }

    /// <summary>Privat – andra användare får bara se åldern.</summary>
    public required DateOnly BirthDate { get; set; }

    /// <summary>Privat – lämnas aldrig ut till andra användare.</summary>
    public required string SexAssignedAtBirth { get; set; }

    /// <summary>När villkoren och integritetspolicyn godkändes. Sätts av servern.</summary>
    public required DateTimeOffset TermsAcceptedAt { get; set; }

    public required DateTimeOffset CreatedAt { get; set; }

    /// <summary>Senaste "Du har redan ett konto"-mejlet, så att ingen kan fylla någon annans inkorg.</summary>
    public DateTimeOffset? AlreadyRegisteredEmailSentAt { get; set; }

    /// <summary>Senaste mejlet med en länk för att välja nytt lösenord (spärrtid, se AccountEmails).</summary>
    public DateTimeOffset? PasswordResetEmailSentAt { get; set; }

    // --- Profil (syns för andra inloggade) ---

    /// <summary>Nyckel för en färdig profilbild, se ProfileLimits.AvatarKeys.</summary>
    public string? Avatar { get; set; }
    public string? City { get; set; }
    public string? County { get; set; }
    public string? Bio { get; set; }
    public string? FavoriteMusic { get; set; }
    public string? FavoriteMovies { get; set; }
    public string? FavoriteBooks { get; set; }
    public string? FavoriteGames { get; set; }
    public List<string> Interests { get; set; } = [];
}
