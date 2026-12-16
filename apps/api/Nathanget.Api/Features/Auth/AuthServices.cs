using Microsoft.AspNetCore.Identity;
using Nathanget.Api.Data;
using Nathanget.Api.Rules;

namespace Nathanget.Api.Features.Auth;

public static class AuthServices
{
    public static IServiceCollection AddAuth(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        services.AddOptions<AuthSettings>()
            .Bind(configuration.GetSection(AuthSettings.Section))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddIdentityCore<AppUser>(o =>
            {
                o.SignIn.RequireConfirmedEmail = true;

                o.User.RequireUniqueEmail = true;
                o.User.AllowedUserNameCharacters =
                    "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789_.-";

                // Längd i stället för krav på specialtecken, samma regel som i formuläret.
                o.Password.RequiredLength = UserLimits.MinPasswordLength;
                o.Password.RequireDigit = false;
                o.Password.RequireLowercase = false;
                o.Password.RequireUppercase = false;
                o.Password.RequireNonAlphanumeric = false;
                o.Password.RequiredUniqueChars = 1;

                // Bromsar gissningar från många IP-adresser. Kort spärr, eftersom vem som
                // helst som kan smeknamnet annars kan låsa ute någon länge.
                o.Lockout.MaxFailedAccessAttempts = 10;
                o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddSignInManager()
            // Token för "Glömt lösenordet?" (UserManager.GeneratePasswordResetTokenAsync). Den
            // innehåller SecurityStamp, så den slutar gälla när lösenordet har bytts.
            .AddTokenProvider<DataProtectorTokenProvider<AppUser>>(TokenOptions.DefaultProvider);
        // Gäller alla Identity-token av den här sorten, men bara återställningen använder dem.
        services.Configure<DataProtectionTokenProviderOptions>(o =>
            o.TokenLifespan = TimeSpan.FromMinutes(UserLimits.PasswordResetLinkMinutes));

        // Högre än Identitys standard (100 000) för PBKDF2-HMAC-SHA512, enligt OWASP.
        services.Configure<PasswordHasherOptions>(o => o.IterationCount = 210_000);
        // Hur snabbt en borttagen användare eller ett lösenordsbyte slår ut gamla cookies.
        services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.FromMinutes(5));

        // Webben använder cookie, mobilen "Authorization: Bearer …". Samma endpoints och regler
        // för båda – headern avgör bara hur användaren identifieras.
        services.AddAuthentication(CookieOrToken)
            .AddPolicyScheme(CookieOrToken, displayName: null, o => o.ForwardDefaultSelector = ctx =>
                UsesToken(ctx.Request) ? IdentityConstants.BearerScheme : IdentityConstants.ApplicationScheme)
            .AddBearerToken(IdentityConstants.BearerScheme, o =>
            {
                // Ett access-token går inte att återkalla, så det är kort. Vid förnyelse
                // kontrolleras kontot på nytt (se AuthEndpoints.RefreshToken).
                o.BearerTokenExpiration = TimeSpan.FromMinutes(15);
                o.RefreshTokenExpiration = TimeSpan.FromDays(14);
            })
            .AddIdentityCookies();
        services.ConfigureApplicationCookie(o =>
        {
            var isDevelopment = environment.IsDevelopment();
            // __Host-: webbläsaren kräver Secure och Path=/, och ingen underdomän kan skriva över den.
            o.Cookie.Name = isDevelopment ? "nathanget" : "__Host-nathanget";
            o.Cookie.HttpOnly = true;
            o.Cookie.SecurePolicy = isDevelopment ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
            // Skydd mot CSRF: cookien följer aldrig med från en annan webbplats.
            o.Cookie.SameSite = SameSiteMode.Strict;
            o.ExpireTimeSpan = TimeSpan.FromDays(7);
            o.SlidingExpiration = true;

            // Ett API svarar med en statuskod, inte med en redirect till en inloggningssida
            // (texten läggs till i ErrorResponse.UseErrorResponses).
            // Byt bara ut enskilda händelser – OnValidatePrincipal kontrollerar SecurityStamp.
            o.Events.OnRedirectToLogin = ctx =>
            {
                ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            };
            o.Events.OnRedirectToAccessDenied = ctx =>
            {
                ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            };
        });
        services.AddAuthorization();

        services.AddSingleton<DummyPassword>();
        services.AddSingleton<VerificationLink>();
        services.AddSingleton<PasswordResetLink>();
        services.AddSingleton<AccountEmailQueue>();
        services.AddScoped<AccountEmails>();
        services.AddHostedService<AccountEmailWorker>();
        services.AddScoped<PendingRegistrationCleanup>();
        services.AddHostedService<PendingRegistrationCleanupWorker>();
        return services;
    }

    private const string CookieOrToken = "CookieOrToken";

    /// <summary>Mobilen (token) i stället för webben (cookie).</summary>
    public static bool UsesToken(HttpRequest request) =>
        request.Headers.Authorization.ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase);
}
