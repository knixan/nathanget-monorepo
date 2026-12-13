using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Nathanget.Api.Data;
using Nathanget.Api.Http;
using Nathanget.Api.Rules;
using Npgsql;

namespace Nathanget.Api.Features.Auth;

/// <summary>
/// Registrering, e-postverifiering och inloggning. Egna endpoints i stället för
/// MapIdentityApi, som bara tar e-post och lösenord – åldersgränsen måste ligga här.
/// </summary>
public static class AuthEndpoints
{
    private const string UsernameTaken = "Smeknamnet är upptaget. Välj ett annat.";
    private const string InvalidLink = "Länken är ogiltig eller har gått ut. Begär en ny.";

    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        // Öppna endpoints som kontrollerar lösenord eller skickar mejl: hård begränsning.
        var open = app.MapGroup("/auth")
            .WithTags("Auth")
            .AllowAnonymous()
            .RequireRateLimiting(RateLimiting.Auth);

        open.MapPost("/register", Register)
            .WithName("Register")
            .WithSummary("Skapar ett konto och skickar ett verifieringsmejl")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesErrors(StatusCodes.Status400BadRequest, StatusCodes.Status409Conflict);
        open.MapPost("/verify-email", VerifyEmail)
            .WithName("VerifyEmail")
            .WithSummary("Bekräftar e-postadressen och loggar in första gången")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesErrors(StatusCodes.Status400BadRequest);
        open.MapPost("/resend-verification", ResendVerification)
            .WithName("ResendVerification")
            .WithSummary("Skickar en ny verifieringslänk – samma svar oavsett om kontot finns")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesErrors(StatusCodes.Status400BadRequest);
        open.MapPost("/login", Login)
            .WithName("Login")
            .WithSummary("Loggar in webben (cookie) med e-post eller smeknamn")
            .Produces<SessionResponse>()
            .ProducesErrors(
                StatusCodes.Status400BadRequest,
                StatusCodes.Status401Unauthorized,
                StatusCodes.Status403Forbidden);

        open.MapPost("/token", CreateToken)
            .WithName("CreateToken")
            .WithSummary("Loggar in mobilen (token) med e-post eller smeknamn")
            .Produces<AccessTokenResponse>()
            .ProducesErrors(
                StatusCodes.Status400BadRequest,
                StatusCodes.Status401Unauthorized,
                StatusCodes.Status403Forbidden);

        var session = app.MapGroup("/auth")
            .WithTags("Auth")
            .RequireRateLimiting(RateLimiting.Api);

        session.MapGet("/session", GetSession)
            .RequireAuthorization()
            .WithName("GetSession")
            .WithSummary("Den inloggade användaren")
            .Produces<SessionResponse>()
            .ProducesErrors(StatusCodes.Status401Unauthorized);
        session.MapPost("/token/refresh", RefreshToken)
            .AllowAnonymous()
            .WithName("RefreshToken")
            .WithSummary("Byter ett refresh-token mot nya tokens")
            .Produces<AccessTokenResponse>()
            .ProducesErrors(StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized);
        session.MapPost("/logout", Logout)
            .AllowAnonymous()
            .WithName("Logout")
            .WithSummary("Loggar ut webben (mobilen slänger sina tokens själv)")
            .Produces(StatusCodes.Status204NoContent);

        return app;
    }

    private static async Task<IResult> Register(
        RegisterRequest request,
        UserManager<AppUser> users,
        DummyPassword dummyPassword,
        VerificationEmail verificationEmail,
        TimeProvider time)
    {
        var now = time.GetUtcNow();
        var input = new RegistrationInput(
            request.Username,
            request.FirstName,
            request.Email,
            request.Password,
            request.BirthDate,
            request.SexAssignedAtBirth,
            request.AcceptTerms);

        // UTC ligger efter svensk tid, så ingen släpps in innan födelsedagen.
        if (!RegistrationRules.TryValidate(input, DateOnly.FromDateTime(now.UtcDateTime), out var valid, out var error))
        {
            return ErrorResponse.Result(StatusCodes.Status400BadRequest, error);
        }

        var user = new AppUser
        {
            UserName = valid.Username,
            Email = valid.Email,
            FirstName = valid.FirstName,
            BirthDate = valid.BirthDate,
            SexAssignedAtBirth = valid.SexAssignedAtBirth,
            TermsAcceptedAt = now,
            CreatedAt = now,
        };

        switch (await CreateAsync(users, user, valid.Password))
        {
            case CreateResult.UsernameTaken:
                return ErrorResponse.Result(StatusCodes.Status409Conflict, UsernameTaken);
            case CreateResult.EmailTaken:
                // Samma svar (och arbete) som för ett nytt konto: avslöja inte att adressen finns.
                dummyPassword.Verify(users.PasswordHasher, valid.Password);
                return Results.NoContent();
            default:
                await verificationEmail.SendAsync(user);
                return Results.NoContent();
        }
    }

    private enum CreateResult
    {
        Created,
        UsernameTaken,
        EmailTaken,
    }

    private static async Task<CreateResult> CreateAsync(UserManager<AppUser> users, AppUser user, string password)
    {
        try
        {
            var result = await users.CreateAsync(user, password);
            if (result.Succeeded)
            {
                return CreateResult.Created;
            }

            var codes = result.Errors.Select(e => e.Code).ToList();
            if (codes.Contains(nameof(IdentityErrorDescriber.DuplicateUserName)))
            {
                return CreateResult.UsernameTaken;
            }
            if (codes.Contains(nameof(IdentityErrorDescriber.DuplicateEmail)))
            {
                return CreateResult.EmailTaken;
            }
            // Reglerna har redan godkänt allt annat, så det här är ett fel i koden (500).
            throw new InvalidOperationException($"Identity nekade kontot: {string.Join(", ", codes)}");
        }
        catch (DbUpdateException ex) when (
            ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } pg)
        {
            // Någon annan hann före mellan Identitys kontroll och INSERT.
            return pg.ConstraintName == AppDbContext.UsernameIndex
                ? CreateResult.UsernameTaken
                : CreateResult.EmailTaken;
        }
    }

    private static async Task<IResult> VerifyEmail(
        VerifyEmailRequest request,
        UserManager<AppUser> users,
        SignInManager<AppUser> signIn)
    {
        // Undantag från "användar-id aldrig från body": ingen är inloggad än, och id:t ger
        // ingenting utan den signerade token som bara finns i mejlet till just den användaren.
        var token = VerificationEmail.DecodeToken(request.Token);
        var user = Guid.TryParse(request.UserId, out var id) ? await users.FindByIdAsync(id.ToString()) : null;
        if (token is null || user is null)
        {
            return ErrorResponse.Result(StatusCodes.Status400BadRequest, InvalidLink);
        }

        var alreadyConfirmed = user.EmailConfirmed;
        if (!(await users.ConfirmEmailAsync(user, token)).Succeeded)
        {
            return ErrorResponse.Result(StatusCodes.Status400BadRequest, InvalidLink);
        }

        // Token går att använda flera gånger tills den går ut. Logga bara in första gången,
        // annars vore ett gammalt mejl en inloggningslänk.
        if (!alreadyConfirmed)
        {
            await signIn.SignInAsync(user, isPersistent: true);
        }
        return Results.NoContent();
    }

    private static async Task<IResult> ResendVerification(
        ResendVerificationRequest request,
        UserManager<AppUser> users,
        VerificationEmail verificationEmail)
    {
        var email = RegistrationRules.NormalizeEmail(request.Email);
        if (!RegistrationRules.IsEmail(email))
        {
            return ErrorResponse.Result(StatusCodes.Status400BadRequest, "Ogiltig e-postadress");
        }

        if (await users.FindByEmailAsync(email) is { } user)
        {
            await verificationEmail.SendAsync(user);
        }
        return Results.NoContent();
    }

    private static async Task<IResult> Login(
        LoginRequest request,
        UserManager<AppUser> users,
        SignInManager<AppUser> signIn,
        DummyPassword dummyPassword)
    {
        var (user, error) = await CheckCredentialsAsync(request, users, signIn, dummyPassword);
        if (user is null)
        {
            return error!;
        }

        await signIn.SignInAsync(user, isPersistent: true);
        return Results.Ok(new SessionResponse(
            user.Id,
            user.UserName!.ToLowerInvariant(),
            user.UserName,
            user.FirstName));
    }

    private static async Task<IResult> CreateToken(
        LoginRequest request,
        UserManager<AppUser> users,
        SignInManager<AppUser> signIn,
        DummyPassword dummyPassword)
    {
        var (user, error) = await CheckCredentialsAsync(request, users, signIn, dummyPassword);
        if (user is null)
        {
            return error!;
        }

        // Bearer-schemat skriver själv svaret med access- och refresh-token.
        return Results.SignIn(
            await signIn.CreateUserPrincipalAsync(user),
            authenticationScheme: IdentityConstants.BearerScheme);
    }

    private static async Task<IResult> RefreshToken(
        RefreshTokenRequest request,
        SignInManager<AppUser> signIn,
        IOptionsMonitor<BearerTokenOptions> options,
        TimeProvider time)
    {
        var ticket = options.Get(IdentityConstants.BearerScheme).RefreshTokenProtector.Unprotect(request.RefreshToken);

        // SecurityStamp ändras vid till exempel lösenordsbyte, och då slutar gamla tokens att gälla.
        if (ticket?.Properties.ExpiresUtc is not { } expires
            || time.GetUtcNow() >= expires
            || await signIn.ValidateSecurityStampAsync(ticket.Principal) is not { } user
            || !await signIn.CanSignInAsync(user))
        {
            return ErrorResponse.Result(StatusCodes.Status401Unauthorized, ErrorResponse.NotLoggedIn);
        }

        return Results.SignIn(
            await signIn.CreateUserPrincipalAsync(user),
            authenticationScheme: IdentityConstants.BearerScheme);
    }

    /// <summary>Gemensam för cookie och token. Ger antingen en användare eller ett felsvar.</summary>
    private static async Task<(AppUser? User, IResult? Error)> CheckCredentialsAsync(
        LoginRequest request,
        UserManager<AppUser> users,
        SignInManager<AppUser> signIn,
        DummyPassword dummyPassword)
    {
        var identifier = request.Identifier.Trim();
        var password = request.Password;
        if (identifier.Length == 0)
        {
            return (null, ErrorResponse.Result(StatusCodes.Status400BadRequest, "Ange e-post eller smeknamn"));
        }
        if (password.Length == 0)
        {
            return (null, ErrorResponse.Result(StatusCodes.Status400BadRequest, "Ange ditt lösenord"));
        }

        // Smeknamn kan inte innehålla @.
        var user = identifier.Contains('@') switch
        {
            true when RegistrationRules.IsEmail(identifier) => await users.FindByEmailAsync(identifier),
            false when RegistrationRules.IsUsername(identifier) => await users.FindByNameAsync(identifier),
            _ => null,
        };

        // Okänt konto, låst konto och fel lösenord ger exakt samma svar. Därför inte
        // PasswordSignInAsync: den svarar "ej verifierad" innan lösenordet har kontrollerats.
        if (user is null || await users.IsLockedOutAsync(user))
        {
            dummyPassword.Verify(users.PasswordHasher, password);
            return (null, WrongCredentials());
        }
        if (!await users.CheckPasswordAsync(user, password))
        {
            await users.AccessFailedAsync(user);
            return (null, WrongCredentials());
        }
        if (!await signIn.CanSignInAsync(user))
        {
            return (null, ErrorResponse.Result(StatusCodes.Status403Forbidden, "Din e-post är inte bekräftad än"));
        }

        await users.ResetAccessFailedCountAsync(user);
        return (user, null);
    }

    private static async Task<IResult> GetSession(ClaimsPrincipal principal, AppDbContext db, CancellationToken ct)
    {
        var id = principal.GetUserId();
        var session = await db.Users
            .Where(u => u.Id == id)
            .Select(u => new SessionResponse(u.Id, u.UserName!.ToLower(), u.UserName!, u.FirstName))
            .SingleOrDefaultAsync(ct);

        // Cookien kan leva några minuter efter att kontot tagits bort.
        return session is null
            ? ErrorResponse.Result(StatusCodes.Status401Unauthorized, ErrorResponse.NotLoggedIn)
            : Results.Ok(session);
    }

    private static async Task<IResult> Logout(SignInManager<AppUser> signIn)
    {
        await signIn.SignOutAsync();
        return Results.NoContent();
    }

    private static IResult WrongCredentials() => ErrorResponse.Result(
        StatusCodes.Status401Unauthorized,
        "Fel uppgifter. Kontrollera e-post/smeknamn och lösenord.");
}
