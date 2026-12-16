namespace Nathanget.Api.Rules;

/// <summary>
/// Gränser för konton – det enda stället där de står. Klienterna får dem genererade
/// via <c>Http/OpenApiContract.cs</c> (<c>pnpm generate:api</c>).
/// </summary>
public static class UserLimits
{
    /// <summary>Lägsta tillåtna ålder för att skapa ett konto på Näthänget.</summary>
    public const int MinAge = 13;

    public const int MinUsernameLength = 2;
    public const int MaxUsernameLength = 30;
    public const string UsernamePattern = "^[a-zA-Z0-9_.-]+$";
    /// <summary>
    /// Smeknamn som ser ut att tillhöra personalen, så att ingen kan låtsas vara det, och
    /// adresser som redan är en sida (/profil/redigera). Jämförs utan siffror och . _ -.
    /// </summary>
    public static readonly IReadOnlyList<string> ReservedUsernames =
    [
        "admin", "administrator", "mod", "moderator", "personal", "support", "system", "redigera",
    ];

    /// <summary>Tjänstens namn får inte finnas någonstans i ett smeknamn.</summary>
    public const string ServiceName = "nathanget";

    public const int MaxFirstNameLength = 50;
    public const int MaxEmailLength = 254;
    public const int MinPasswordLength = 8;
    public const int MaxPasswordLength = 128;

    /// <summary>
    /// Så länge gäller bekräftelselänken. Sedan raderas registreringen. Når klienterna via
    /// OpenApiContract (visas i integritetspolicyn).
    /// </summary>
    public const int PendingRegistrationDays = 7;

    /// <summary>
    /// Minsta tid mellan två bekräftelsemejl till samma adress. Når klienterna via
    /// OpenApiContract (visas när man ber om en ny länk).
    /// </summary>
    public const int VerificationEmailCooldownMinutes = 1;

    /// <summary>
    /// Så länge gäller länken för att välja ett nytt lösenord. Kort, eftersom den kan ta över
    /// ett konto. Når klienterna via OpenApiContract.
    /// </summary>
    public const int PasswordResetLinkMinutes = 60;

    /// <summary>
    /// Minsta tid mellan två återställningsmejl till samma adress, så att ingen kan fylla någon
    /// annans inkorg. Når klienterna via OpenApiContract.
    /// </summary>
    public const int PasswordResetEmailCooldownMinutes = 5;

    public static readonly IReadOnlyList<string> SexAssignedAtBirthValues = ["tjej", "kille"];
}
