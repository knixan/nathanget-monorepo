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
    public const int MaxFirstNameLength = 50;
    public const int MaxEmailLength = 254;
    public const int MinPasswordLength = 8;
    public const int MaxPasswordLength = 128;

    public static readonly IReadOnlyList<string> SexAssignedAtBirthValues = ["tjej", "kille"];
}
