using System.Net;
using System.Threading.Channels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Nathanget.Api.Data;
using Nathanget.Api.Features.Email;
using Nathanget.Api.Rules;

namespace Nathanget.Api.Features.Auth;

/// <summary>
/// E-postadresser som ska få ett mejl om sitt konto. Endpointen lägger bara adressen i kön.
/// Om den har ett konto kontrolleras först efter svaret, så varken svaret eller svarstiden
/// kan avslöja det. Kön ligger i minnet – startar servern om får användaren begära en ny länk.
/// </summary>
public sealed class AccountEmailQueue(ILogger<AccountEmailQueue> logger)
{
    private readonly Channel<string> _channel = Channel.CreateBounded<string>(1_000);

    public void Enqueue(string email)
    {
        if (!_channel.Writer.TryWrite(email))
        {
            logger.LogError("Kön för kontomejl är full – ett mejl skickades inte");
        }
    }

    public IAsyncEnumerable<string> ReadAllAsync(CancellationToken cancellationToken) =>
        _channel.Reader.ReadAllAsync(cancellationToken);
}

/// <summary>Väljer rätt mejl till en adress. Adressen ska vara städad (RegistrationRules.NormalizeEmail).</summary>
/// <remarks>
/// Mejlen innehåller aldrig smeknamn eller annat från den som registrerade sig. Annars kunde
/// någon skicka ett eget meddelande till ett barn genom oss.
/// </remarks>
public sealed class AccountEmails(
    AppDbContext db,
    ILookupNormalizer normalizer,
    EmailQueue queue,
    VerificationLink link,
    IOptions<AuthSettings> settings,
    TimeProvider time,
    ILogger<AccountEmails> logger)
{
    /// <summary>Minsta tid mellan två bekräftelsemejl till samma adress.</summary>
    public static readonly TimeSpan ConfirmCooldown =
        TimeSpan.FromMinutes(UserLimits.VerificationEmailCooldownMinutes);

    /// <summary>Minsta tid mellan två "Du har redan ett konto" till samma adress.</summary>
    public static readonly TimeSpan AlreadyRegisteredCooldown = TimeSpan.FromDays(1);

    public async Task SendAsync(string email, CancellationToken ct)
    {
        var normalized = normalizer.NormalizeEmail(email);
        if (await db.Users.AnyAsync(u => u.NormalizedEmail == normalized, ct))
        {
            // Uppgifterna från registreringen behövs inte: adressen har redan ett konto.
            await db.PendingRegistrations.Where(p => p.Email == email).ExecuteDeleteAsync(ct);
            await SendAlreadyRegisteredAsync(email, normalized, ct);
        }
        else
        {
            await SendConfirmAsync(email, ct);
        }
    }

    private async Task SendConfirmAsync(string email, CancellationToken ct)
    {
        var now = time.GetUtcNow();
        var oldest = now - ConfirmCooldown;

        // Spärrtiden kontrolleras och sätts i samma UPDATE, så att två samtidiga försök ger ett mejl.
        var claimed = await db.PendingRegistrations
            .Where(p => p.Email == email && (p.EmailSentAt == null || p.EmailSentAt <= oldest))
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.EmailSentAt, now), ct);
        if (claimed == 0)
        {
            return;
        }

        var id = await db.PendingRegistrations.Where(p => p.Email == email).Select(p => p.Id).SingleOrDefaultAsync(ct);
        if (id == Guid.Empty)
        {
            return;
        }

        Enqueue(
            email,
            "Bekräfta din e-postadress — Näthänget",
            $"Öppna länken och skriv lösenordet du valde, så är ditt konto klart. Länken gäller i {UserLimits.PendingRegistrationDays} dagar.",
            link.Create(id),
            "Har du inte registrerat dig? Då kan du strunta i mejlet. Inget konto skapas.");
    }

    private async Task SendAlreadyRegisteredAsync(string email, string normalized, CancellationToken ct)
    {
        var now = time.GetUtcNow();
        var oldest = now - AlreadyRegisteredCooldown;
        var claimed = await db.Users
            .Where(u => u.NormalizedEmail == normalized
                && (u.AlreadyRegisteredEmailSentAt == null || u.AlreadyRegisteredEmailSentAt <= oldest))
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.AlreadyRegisteredEmailSentAt, now), ct);
        if (claimed == 0)
        {
            return;
        }

        Enqueue(
            email,
            "Du har redan ett konto — Näthänget",
            "Någon, kanske du, försökte registrera sig eller få en ny bekräftelselänk. Din e-postadress har redan ett konto som är bekräftat. Logga in här:",
            settings.Value.WebPage("/login"),
            "Var det inte du? Då kan du strunta i mejlet. Ingenting har ändrats på ditt konto.");
    }

    private void Enqueue(string to, string subject, string intro, string url, string notYou)
    {
        var htmlUrl = WebUtility.HtmlEncode(url);
        var queued = queue.TryEnqueue(new EmailMessage(
            to,
            subject,
            $"{intro}\n\n{url}\n\n{notYou}",
            $"<p>{intro}</p><p><a href=\"{htmlUrl}\">{htmlUrl}</a></p><p>{notYou}</p>"));
        if (!queued)
        {
            logger.LogError("Mejlkön är full – ett mejl skickades inte");
        }
    }
}

public sealed class AccountEmailWorker(
    AccountEmailQueue queue,
    IServiceScopeFactory scopes,
    ILogger<AccountEmailWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var email in queue.ReadAllAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<AccountEmails>().SendAsync(email, stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                // Ett fel får inte stoppa kön. Adressen loggas inte.
                logger.LogError(ex, "Kunde inte förbereda ett kontomejl");
            }
        }
    }
}
