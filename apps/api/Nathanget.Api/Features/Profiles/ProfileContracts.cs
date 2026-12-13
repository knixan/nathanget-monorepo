namespace Nathanget.Api.Features.Profiles;

/// <summary>Hela profilen skickas varje gång. <c>""</c> = inget valt.</summary>
public sealed record UpdateProfileRequest(
    string Avatar,
    string City,
    string County,
    string Bio,
    string FavoriteMusic,
    string FavoriteMovies,
    string FavoriteBooks,
    string FavoriteGames,
    string[] Interests);

/// <summary>Den inloggades egen profil.</summary>
public sealed record OwnProfileResponse(
    Guid Id,
    string Username,
    string DisplayUsername,
    string? FirstName,
    string? Avatar,
    string? City,
    string? County,
    string? Bio,
    string? FavoriteMusic,
    string? FavoriteMovies,
    string? FavoriteBooks,
    string? FavoriteGames,
    IReadOnlyList<string> Interests);

/// <summary>
/// Det andra användare får se. Lägg aldrig till e-post, födelsedatum eller kön vid födseln –
/// ProfileTests kontrollerar exakt vilka fält som finns.
/// </summary>
public sealed record PublicProfileResponse(
    string Username,
    string DisplayUsername,
    string? FirstName,
    string? Avatar,
    string? City,
    string? County,
    string? Bio,
    string? FavoriteMusic,
    string? FavoriteMovies,
    string? FavoriteBooks,
    string? FavoriteGames,
    IReadOnlyList<string> Interests,
    int Age,
    DateTimeOffset CreatedAt);
