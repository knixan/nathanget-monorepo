using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Nathanget.Api.Data;
using Nathanget.Api.Features.Auth;
using Nathanget.Api.Http;
using Nathanget.Api.Rules;

namespace Nathanget.Api.Features.Profiles;

/// <summary>Egen profil och andras publika profil. Allt kräver inloggning.</summary>
public static class ProfileEndpoints
{
    public static IEndpointRouteBuilder MapProfileEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("")
            .WithTags("Profil")
            .RequireAuthorization()
            .RequireRateLimiting(RateLimiting.Api);

        group.MapGet("/me/profile", GetOwnProfile)
            .WithName("GetMyProfile")
            .WithSummary("Den inloggades egen profil")
            .Produces<OwnProfileResponse>()
            .ProducesErrors(StatusCodes.Status401Unauthorized);
        group.MapPatch("/me/profile", UpdateOwnProfile)
            .WithName("UpdateMyProfile")
            .WithSummary("Sparar den egna profilen")
            .Produces<OwnProfileResponse>()
            .ProducesErrors(StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized);
        group.MapGet("/users/{username}", GetPublicProfile)
            .WithName("GetUserProfile")
            .WithSummary("En annan användares profil – ålder i stället för födelsedatum")
            .Produces<PublicProfileResponse>()
            .ProducesErrors(StatusCodes.Status401Unauthorized, StatusCodes.Status404NotFound);

        return app;
    }

    private static async Task<IResult> GetOwnProfile(ClaimsPrincipal principal, AppDbContext db, CancellationToken ct)
    {
        var id = principal.GetUserId();
        var profile = await db.Users
            .Where(u => u.Id == id)
            .Select(u => new OwnProfileResponse(
                u.Id,
                u.UserName!.ToLower(),
                u.UserName!,
                u.FirstName,
                u.Avatar,
                u.City,
                u.County,
                u.Bio,
                u.FavoriteMusic,
                u.FavoriteMovies,
                u.FavoriteBooks,
                u.FavoriteGames,
                u.Interests))
            .SingleOrDefaultAsync(ct);

        // Cookien kan leva några minuter efter att kontot tagits bort.
        return profile is null
            ? ErrorResponse.Result(StatusCodes.Status401Unauthorized, ErrorResponse.NotLoggedIn)
            : Results.Ok(profile);
    }

    private static async Task<IResult> UpdateOwnProfile(
        UpdateProfileRequest request,
        ClaimsPrincipal principal,
        AppDbContext db,
        CancellationToken ct)
    {
        var input = new ProfileInput(
            request.Avatar,
            request.City,
            request.County,
            request.Bio,
            request.FavoriteMusic,
            request.FavoriteMovies,
            request.FavoriteBooks,
            request.FavoriteGames,
            request.Interests);
        if (!ProfileRules.TryValidate(input, out var p, out var error))
        {
            return ErrorResponse.Result(StatusCodes.Status400BadRequest, error);
        }

        // En enda UPDATE av just de här kolumnerna – inget annat på kontot kan följa med.
        var id = principal.GetUserId();
        await db.Users
            .Where(u => u.Id == id)
            .ExecuteUpdateAsync(
                s => s
                    .SetProperty(u => u.Avatar, p.Avatar)
                    .SetProperty(u => u.City, p.City)
                    .SetProperty(u => u.County, p.County)
                    .SetProperty(u => u.Bio, p.Bio)
                    .SetProperty(u => u.FavoriteMusic, p.FavoriteMusic)
                    .SetProperty(u => u.FavoriteMovies, p.FavoriteMovies)
                    .SetProperty(u => u.FavoriteBooks, p.FavoriteBooks)
                    .SetProperty(u => u.FavoriteGames, p.FavoriteGames)
                    .SetProperty(u => u.Interests, p.Interests),
                ct);

        return await GetOwnProfile(principal, db, ct);
    }

    private static async Task<IResult> GetPublicProfile(
        string username,
        AppDbContext db,
        TimeProvider time,
        CancellationToken ct)
    {
        var normalized = username.ToUpperInvariant();
        var found = !RegistrationRules.IsUsername(username)
            ? null
            : await db.Users
                .Where(u => u.NormalizedUserName == normalized)
                .Select(u => new
                {
                    u.UserName,
                    u.FirstName,
                    u.Avatar,
                    u.City,
                    u.County,
                    u.Bio,
                    u.FavoriteMusic,
                    u.FavoriteMovies,
                    u.FavoriteBooks,
                    u.FavoriteGames,
                    u.Interests,
                    u.BirthDate,
                    u.CreatedAt,
                })
                .SingleOrDefaultAsync(ct);
        if (found is null)
        {
            return ErrorResponse.Result(StatusCodes.Status404NotFound, "Profilen finns inte");
        }

        // Exakt födelsedatum lämnar aldrig servern – bara åldern.
        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        return Results.Ok(new PublicProfileResponse(
            found.UserName!.ToLowerInvariant(),
            found.UserName,
            found.FirstName,
            found.Avatar,
            found.City,
            found.County,
            found.Bio,
            found.FavoriteMusic,
            found.FavoriteMovies,
            found.FavoriteBooks,
            found.FavoriteGames,
            found.Interests,
            Age.Calculate(found.BirthDate, today),
            found.CreatedAt));
    }
}
