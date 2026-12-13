using System.Diagnostics.CodeAnalysis;

namespace Nathanget.Api.Rules;

/// <summary>Rå input från klienten. <c>""</c> betyder "inget valt" (som i profileSchema).</summary>
public sealed record ProfileInput(
    string? Avatar,
    string? City,
    string? County,
    string? Bio,
    string? FavoriteMusic,
    string? FavoriteMovies,
    string? FavoriteBooks,
    string? FavoriteGames,
    IReadOnlyList<string?>? Interests);

/// <summary>Kontrollerad och städad profil. <c>null</c> = inget angivet.</summary>
public sealed record ValidProfile(
    string? Avatar,
    string? City,
    string? County,
    string? Bio,
    string? FavoriteMusic,
    string? FavoriteMovies,
    string? FavoriteBooks,
    string? FavoriteGames,
    List<string> Interests);

/// <summary>
/// Serverns kontroll av profilen. Samma feltexter som i <c>packages/api-client/src/messages.ts</c>.
/// Rena regler: ingen databas, HttpContext eller konfiguration (se ProfileRulesTests).
/// </summary>
public static class ProfileRules
{
    private const string InvalidData = "Ogiltig data";

    /// <summary>Vid <c>false</c> innehåller <paramref name="error"/> det första felet.</summary>
    public static bool TryValidate(
        ProfileInput input,
        [NotNullWhen(true)] out ValidProfile? valid,
        [NotNullWhen(false)] out string? error)
    {
        valid = null;

        // Alla fält krävs. Annars skulle ett glömt fält tolkas som tomt och radera det sparade.
        string?[] texts =
        [
            input.Avatar, input.City, input.County, input.Bio,
            input.FavoriteMusic, input.FavoriteMovies, input.FavoriteBooks, input.FavoriteGames,
        ];
        if (input.Interests is null || texts.Any(IsInvalidText) || input.Interests.Any(IsInvalidText))
        {
            error = InvalidData;
            return false;
        }

        var city = Clean(input.City);
        var bio = Clean(input.Bio);
        var music = Clean(input.FavoriteMusic);
        var movies = Clean(input.FavoriteMovies);
        var books = Clean(input.FavoriteBooks);
        var games = Clean(input.FavoriteGames);
        var interests = input.Interests.Select(i => i!.Trim()).ToList();

        error = OneOf(input.Avatar!, ProfileLimits.AvatarKeys, "Ogiltig profilbild")
            ?? TooLong(city, ProfileLimits.MaxCityLength, $"Orten får vara högst {ProfileLimits.MaxCityLength} tecken")
            ?? OneOf(input.County!, ProfileLimits.SwedishCounties, "Välj ett giltigt län")
            ?? TooLong(bio, ProfileLimits.MaxBioLength, $"Om mig får vara högst {ProfileLimits.MaxBioLength} tecken")
            ?? FavoriteError(music)
            ?? FavoriteError(movies)
            ?? FavoriteError(books)
            ?? FavoriteError(games)
            ?? InterestsError(interests);
        if (error is not null)
        {
            return false;
        }

        valid = new ValidProfile(
            NullIfEmpty(input.Avatar!),
            NullIfEmpty(city),
            NullIfEmpty(input.County!),
            NullIfEmpty(bio),
            NullIfEmpty(music),
            NullIfEmpty(movies),
            NullIfEmpty(books),
            NullIfEmpty(games),
            // Dubbletter tas bort oavsett stora och små bokstäver; den första behålls.
            [.. interests.DistinctBy(i => i.ToLowerInvariant())]);
        return true;
    }

    /// <summary>PostgreSQL kan inte spara NUL-tecken i text (skulle annars ge 500).</summary>
    private static bool IsInvalidText(string? value) => value is null || value.Contains('\0');

    private static string Clean(string? value) => value!.Trim();

    private static string? NullIfEmpty(string value) => value.Length == 0 ? null : value;

    private static string? TooLong(string value, int max, string message) => value.Length > max ? message : null;

    private static string? FavoriteError(string value) =>
        TooLong(value, ProfileLimits.MaxFavoriteLength, $"Max {ProfileLimits.MaxFavoriteLength} tecken");

    private static string? OneOf(string value, IReadOnlyList<string> allowed, string message) =>
        value.Length == 0 || allowed.Contains(value) ? null : message;

    private static string? InterestsError(List<string> interests)
    {
        if (interests.Count > ProfileLimits.MaxInterests)
        {
            return $"Max {ProfileLimits.MaxInterests} intressen";
        }
        if (interests.Any(i => i.Length == 0))
        {
            return "Tomt intresse";
        }
        return interests.Any(i => i.Length > ProfileLimits.MaxInterestLength)
            ? $"Max {ProfileLimits.MaxInterestLength} tecken per intresse"
            : null;
    }
}
