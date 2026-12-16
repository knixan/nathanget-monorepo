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
/// Registrering, e-postverifiering, inloggning och lösenord. Egna endpoints i stället för
/// MapIdentityApi, som bara tar e-post och lösenord – åldersgränsen måste ligga här.
/// </summary>
public static class AuthEndpoints
{
    private const string UsernameTaken = "Smeknamnet är upptaget. Välj ett annat.";
    private const string WrongRegistrationPassword =
        "Fel lösenord. Skriv det du valde när du registrerade dig senast.";
    private const string InvalidLink = "Länken är ogiltig eller har gått ut.";
    private const string WrongCurrentPassword = "Fel lösenord. Skriv lösenordet du loggar in med nu.";

    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        // Öppna endpoints som kontrollerar lösenord eller skickar mejl: hård begränsning.
        var open = app.MapGroup("/auth")
            .WithTags("Auth")
            .AllowAnonymous()
            .RequireRateLimiting(RateLimiting.Auth);

        open.MapPost("/register", Register)
            .WithName("Register")
            .WithSummary("Sparar en registrering och skickar ett mejl – samma svar oavsett om adressen har ett konto")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesErrors(StatusCodes.Status400BadRequest, StatusCodes.Status409Conflict);
        open.MapPost("/verify-email", VerifyEmail)
            .WithName("VerifyEmail")
            .WithSummary("Bekräftar e-postadressen med länken och lösenordet, skapar kontot och loggar in")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesErrors(
                StatusCodes.Status400BadRequest,
                StatusCodes.Status401Unauthorized,
                StatusCodes.Status404NotFound,
                StatusCodes.Status409Conflict);
        open.MapPost("/resend-verification", ResendVerification)
            .WithName("ResendVerification")
            .WithSummary("Skickar en ny verifieringslänk – samma svar oavsett om kontot finns")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesErrors(StatusCodes.Status400BadRequest);
        open.MapPost("/login", Login)
            .WithName("Login")
            .WithSummary("Loggar in webben (cookie) med e-post eller smeknamn")
            .Produces<SessionResponse>()
            .ProducesErrors(StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized);

        open.MapPost("/forgot-password", ForgotPassword)
            .WithName("ForgotPassword")
            .WithSummary("Skickar en länk för att välja nytt lösenord – samma svar oavsett om adressen har ett konto")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesErrors(StatusCodes.Status400BadRequest);
        open.MapPost("/reset-password", ResetPassword)
            .WithName("ResetPassword")
            .WithSummary("Väljer ett nytt lösenord med länken från mejlet och loggar ut alla inloggningar")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesErrors(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound);

        open.MapPost("/token", CreateToken)
            .WithName("CreateToken")
            .WithSummary("Loggar in mobilen (token) med e-post eller smeknamn")
            .Produces<AccessTokenResponse>()
            .ProducesErrors(StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized);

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
        // Kontrollerar ett lösenord, så samma hårda begränsning som de öppna.
        app.MapPost("/auth/change-password", ChangePassword)
            .WithTags("Auth")
            .RequireAuthorization()
            .RequireRateLimiting(RateLimiting.Auth)
            .WithName("ChangePassword")
            .WithSummary("Byter lösenord och loggar ut alla andra inloggningar")
            .Produces(StatusCodes.Status204NoContent)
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
        AppDbContext db,
        UserManager<AppUser> users,
        AccountEmailQueue emails,
        TimeProvider time,
        CancellationToken ct)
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

        // Bara konton räknas, inte andra som väntar på att bekräftas. Annars blev smeknamnet
        // upptaget bara när adressen är ny, och två registreringar i rad avslöjade kontot.
        var normalizedUsername = users.NormalizeName(valid.Username);
        if (await db.Users.AnyAsync(u => u.NormalizedUserName == normalizedUsername, ct))
        {
            return ErrorResponse.Result(StatusCodes.Status409Conflict, UsernameTaken);
        }

        var pending = new PendingRegistration
        {
            Id = Guid.NewGuid(),
            Email = valid.Email,
            Username = valid.Username,
            FirstName = valid.FirstName,
            BirthDate = valid.BirthDate,
            SexAssignedAtBirth = valid.SexAssignedAtBirth,
            PasswordHash = "",
            CreatedAt = now,
        };
        pending.PasswordHash = users.PasswordHasher.HashPassword(ToUser(pending, now), valid.Password);

        // Här kontrolleras medvetet inte om adressen har ett konto. Det görs efter svaret, när
        // rätt mejl väljs (se AccountEmails), så svaret är detsamma och tar lika lång tid.
        await SavePendingAsync(db, pending, ct);
        emails.Enqueue(valid.Email, AccountEmailKind.Registration);
        return Results.NoContent();
    }

    /// <summary>
    /// En rad per adress, i ett enda anrop så att samtidiga registreringar inte krockar. En ny
    /// registrering ersätter alla uppgifter, aldrig bara några: de hör ihop med lösenordet.
    /// Id och EmailSentAt behålls (se <see cref="PendingRegistration"/>).
    /// </summary>
    private static Task SavePendingAsync(AppDbContext db, PendingRegistration p, CancellationToken ct) =>
        db.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO "PendingRegistrations"
                ("Id", "Email", "Username", "FirstName", "BirthDate", "SexAssignedAtBirth", "PasswordHash", "CreatedAt")
            VALUES
                ({p.Id}, {p.Email}, {p.Username}, {p.FirstName}, {p.BirthDate}, {p.SexAssignedAtBirth}, {p.PasswordHash}, {p.CreatedAt})
            ON CONFLICT ("Email") DO UPDATE SET
                "Username" = EXCLUDED."Username",
                "FirstName" = EXCLUDED."FirstName",
                "BirthDate" = EXCLUDED."BirthDate",
                "SexAssignedAtBirth" = EXCLUDED."SexAssignedAtBirth",
                "PasswordHash" = EXCLUDED."PasswordHash",
                "CreatedAt" = EXCLUDED."CreatedAt"
            """,
            ct);

    private static AppUser ToUser(PendingRegistration pending, DateTimeOffset now) => new()
    {
        UserName = pending.Username,
        Email = pending.Email,
        EmailConfirmed = true,
        PasswordHash = pending.PasswordHash,
        FirstName = pending.FirstName,
        BirthDate = pending.BirthDate,
        SexAssignedAtBirth = pending.SexAssignedAtBirth,
        TermsAcceptedAt = pending.CreatedAt,
        CreatedAt = now,
    };

    private enum CreateResult
    {
        Created,
        UsernameTaken,
        EmailTaken,
    }

    private static async Task<CreateResult> CreateAsync(UserManager<AppUser> users, AppUser user)
    {
        try
        {
            var result = await users.CreateAsync(user);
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
        AppDbContext db,
        UserManager<AppUser> users,
        SignInManager<AppUser> signIn,
        VerificationLink link,
        TimeProvider time,
        CancellationToken ct)
    {
        var now = time.GetUtcNow();
        var expired = PendingRegistrationCleanup.ExpiredAt(now);
        var pending = link.Read(request.Token) is { } id
            ? await db.PendingRegistrations.AsNoTracking()
                .SingleOrDefaultAsync(p => p.Id == id && p.CreatedAt > expired, ct)
            : null;
        if (pending is null)
        {
            return ErrorResponse.Result(StatusCodes.Status404NotFound, InvalidLink);
        }

        // Länken visar att man äger adressen, lösenordet att det var man själv som registrerade
        // sig. Utan lösenordet kunde någon annan registrera adressen och få ägaren att bekräfta.
        var user = ToUser(pending, now);
        if (users.PasswordHasher.VerifyHashedPassword(user, pending.PasswordHash, request.Password)
            == PasswordVerificationResult.Failed)
        {
            return ErrorResponse.Result(StatusCodes.Status401Unauthorized, WrongRegistrationPassword);
        }

        if (request.Username?.Trim() is { } username)
        {
            if (RegistrationRules.NewUsernameError(username) is { } error)
            {
                return ErrorResponse.Result(StatusCodes.Status400BadRequest, error);
            }
            user.UserName = username;
        }

        // Båda eller inget. Villkoret på lösenordet: en ny registrering kan ha ersatt
        // uppgifterna sedan lösenordet kontrollerades, och då gäller inte kontrollen längre.
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var deleted = await db.PendingRegistrations
            .Where(p => p.Id == pending.Id && p.PasswordHash == pending.PasswordHash)
            .ExecuteDeleteAsync(ct);
        if (deleted == 0)
        {
            return ErrorResponse.Result(StatusCodes.Status404NotFound, InvalidLink);
        }
        switch (await CreateAsync(users, user))
        {
            case CreateResult.UsernameTaken:
                return ErrorResponse.Result(StatusCodes.Status409Conflict, UsernameTaken);
            case CreateResult.EmailTaken:
                return ErrorResponse.Result(StatusCodes.Status404NotFound, InvalidLink);
        }
        await transaction.CommitAsync(ct);

        await signIn.SignInAsync(user, isPersistent: true);
        return Results.NoContent();
    }

    private static IResult ResendVerification(ResendVerificationRequest request, AccountEmailQueue emails)
    {
        var email = RegistrationRules.NormalizeEmail(request.Email);
        if (!RegistrationRules.IsEmail(email))
        {
            return ErrorResponse.Result(StatusCodes.Status400BadRequest, "Ogiltig e-postadress");
        }

        emails.Enqueue(email, AccountEmailKind.Registration);
        return Results.NoContent();
    }

    private static IResult ForgotPassword(ForgotPasswordRequest request, AccountEmailQueue emails)
    {
        var email = RegistrationRules.NormalizeEmail(request.Email);
        if (!RegistrationRules.IsEmail(email))
        {
            return ErrorResponse.Result(StatusCodes.Status400BadRequest, "Ogiltig e-postadress");
        }

        // Om adressen har ett konto avgörs efter svaret (se AccountEmails).
        emails.Enqueue(email, AccountEmailKind.PasswordReset);
        return Results.NoContent();
    }

    private static async Task<IResult> ResetPassword(
        ResetPasswordRequest request,
        UserManager<AppUser> users,
        SignInManager<AppUser> signIn,
        PasswordResetLink link,
        AccountEmails emails,
        AppDbContext db,
        CancellationToken ct)
    {
        // Länken först: är den död hjälper det inte att rätta lösenordet.
        var reset = link.Read(request.Token);
        var user = reset is { } r ? await users.FindByIdAsync(r.UserId.ToString()) : null;
        if (user is null || !await users.VerifyUserTokenAsync(
                user,
                users.Options.Tokens.PasswordResetTokenProvider,
                UserManager<AppUser>.ResetPasswordTokenPurpose,
                reset!.Value.IdentityToken))
        {
            return ErrorResponse.Result(StatusCodes.Status404NotFound, InvalidLink);
        }

        if (RegistrationRules.PasswordError(request.Password) is { } error)
        {
            return ErrorResponse.Result(StatusCodes.Status400BadRequest, error);
        }

        // Byter SecurityStamp: länken slutar gälla och alla inloggningar loggas ut. Två samtidiga
        // anrop med samma länk ger ConcurrencyFailure för det andra.
        var result = await users.ResetPasswordAsync(user, reset.Value.IdentityToken, request.Password);
        if (!result.Succeeded)
        {
            var codes = result.Errors.Select(e => e.Code).ToList();
            if (codes.Contains(nameof(IdentityErrorDescriber.InvalidToken))
                || codes.Contains(nameof(IdentityErrorDescriber.ConcurrencyFailure)))
            {
                return ErrorResponse.Result(StatusCodes.Status404NotFound, InvalidLink);
            }
            // Reglerna har redan godkänt lösenordet, så det här är ett fel i koden (500).
            throw new InvalidOperationException($"Identity nekade lösenordet: {string.Join(", ", codes)}");
        }

        // Länken visar att man äger adressen, så spärren efter felaktiga inloggningar tas bort.
        await db.Users
            .Where(u => u.Id == user.Id)
            .ExecuteUpdateAsync(s => s
                .SetProperty(u => u.AccessFailedCount, 0)
                .SetProperty(u => u.LockoutEnd, (DateTimeOffset?)null), ct);
        // Var webbläsaren inloggad tas cookien bort direkt, i stället för efter några minuter.
        // Man loggar in igen med det nya lösenordet.
        await signIn.SignOutAsync();
        emails.EnqueuePasswordChanged(user.Email!);
        return Results.NoContent();
    }

    private static async Task<IResult> ChangePassword(
        ChangePasswordRequest request,
        ClaimsPrincipal principal,
        HttpContext http,
        UserManager<AppUser> users,
        SignInManager<AppUser> signIn,
        AccountEmails emails,
        AppDbContext db,
        TimeProvider time)
    {
        var user = await users.FindByIdAsync(principal.GetUserId().ToString());
        if (user is null)
        {
            return ErrorResponse.Result(StatusCodes.Status401Unauthorized, ErrorResponse.NotLoggedIn);
        }
        if (RegistrationRules.CurrentPasswordError(request.CurrentPassword) is { } missing)
        {
            return ErrorResponse.Result(StatusCodes.Status400BadRequest, missing);
        }

        // Samma spärr som vid inloggningen: den som lånar en inloggad mobil ska inte kunna gissa
        // sig fram till lösenordet och byta det. Det nuvarande lösenordet kontrolleras före det
        // nya, så att varje felaktig gissning räknas, oavsett vad som står i det nya fältet.
        if (await users.IsLockedOutAsync(user))
        {
            return ErrorResponse.Result(
                StatusCodes.Status401Unauthorized,
                "För många felaktiga försök. Vänta några minuter och försök igen.");
        }
        if (!await users.CheckPasswordAsync(user, request.CurrentPassword))
        {
            await CountFailedLoginAsync(db, user.Id, users.Options.Lockout, time.GetUtcNow());
            return ErrorResponse.Result(StatusCodes.Status401Unauthorized, WrongCurrentPassword);
        }
        if (RegistrationRules.PasswordError(request.NewPassword) is { } error)
        {
            return ErrorResponse.Result(StatusCodes.Status400BadRequest, error);
        }

        // Byter SecurityStamp, så alla inloggningar slutar gälla: andra cookies inom
        // SecurityStampValidatorOptions.ValidationInterval, refresh-token direkt.
        var result = await users.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
        {
            var codes = result.Errors.Select(e => e.Code).ToList();
            // Ett annat anrop hann byta lösenordet först, så det nuvarande stämmer inte längre.
            if (codes.Contains(nameof(IdentityErrorDescriber.ConcurrencyFailure)))
            {
                return ErrorResponse.Result(StatusCodes.Status401Unauthorized, WrongCurrentPassword);
            }
            throw new InvalidOperationException($"Identity nekade lösenordet: {string.Join(", ", codes)}");
        }
        await users.ResetAccessFailedCountAsync(user);

        // Den som bytte är kvar inloggad: webben får en ny cookie med den nya SecurityStamp.
        // SignInAsync i stället för RefreshSignInAsync: all inloggning här är redan bestående,
        // och RefreshSignInAsync loggar ut om cookien inte går att läsa igen i samma anrop.
        // Mobilen loggar in igen själv med det nya lösenordet.
        if (!AuthServices.UsesToken(http.Request))
        {
            await signIn.SignInAsync(user, isPersistent: true);
        }
        emails.EnqueuePasswordChanged(user.Email!);
        return Results.NoContent();
    }

    private static async Task<IResult> Login(
        LoginRequest request,
        UserManager<AppUser> users,
        SignInManager<AppUser> signIn,
        DummyPassword dummyPassword,
        AppDbContext db,
        TimeProvider time)
    {
        var (user, error) = await CheckCredentialsAsync(request, users, signIn, dummyPassword, db, time);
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
        DummyPassword dummyPassword,
        AppDbContext db,
        TimeProvider time)
    {
        var (user, error) = await CheckCredentialsAsync(request, users, signIn, dummyPassword, db, time);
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
        DummyPassword dummyPassword,
        AppDbContext db,
        TimeProvider time)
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

        // Okänt konto, låst konto och fel lösenord ger samma svar efter samma arbete: en
        // hashning och en UPDATE. Den som inte har bekräftat sin e-post har inget konto än och
        // får alltså också det svaret.
        var known = user is not null && !await users.IsLockedOutAsync(user);
        if (!known)
        {
            dummyPassword.Verify(users.PasswordHasher, password);
        }
        if (!known || !await users.CheckPasswordAsync(user!, password) || !await signIn.CanSignInAsync(user!))
        {
            await CountFailedLoginAsync(db, known ? user!.Id : Guid.Empty, users.Options.Lockout, time.GetUtcNow());
            return (null, WrongCredentials());
        }

        await users.ResetAccessFailedCountAsync(user!);
        return (user, null);
    }

    /// <summary>
    /// Samma regel som UserManager.AccessFailedAsync, men i en enda UPDATE. Den gör annars flera
    /// frågor för konton som finns, vilket syns på svarstiden, och tappar räkningen när två
    /// försök sker samtidigt. För ett okänt konto (<c>Guid.Empty</c>) träffar den ingen rad.
    /// </summary>
    private static Task CountFailedLoginAsync(AppDbContext db, Guid userId, LockoutOptions lockout, DateTimeOffset now)
    {
        var countBeforeLockout = lockout.MaxFailedAccessAttempts - 1;
        DateTimeOffset? lockedUntil = now + lockout.DefaultLockoutTimeSpan;
        return db.Users
            .Where(u => u.Id == userId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(u => u.LockoutEnd, u => u.AccessFailedCount >= countBeforeLockout ? lockedUntil : u.LockoutEnd)
                .SetProperty(u => u.AccessFailedCount, u => u.AccessFailedCount >= countBeforeLockout ? 0 : u.AccessFailedCount + 1));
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
