using System.Net;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using Nathanget.Api.Data;
using Nathanget.Api.Features.Email;

namespace Nathanget.Api.Features.Auth;

/// <summary>Skapar och köar mejlet med verifieringslänken.</summary>
public sealed class VerificationEmail(
    UserManager<AppUser> users,
    EmailQueue queue,
    IOptions<AuthSettings> settings,
    TimeProvider time,
    ILogger<VerificationEmail> logger)
{
    /// <summary>Minsta tid mellan två mejl till samma adress.</summary>
    public static readonly TimeSpan Cooldown = TimeSpan.FromMinutes(1);

    public async Task SendAsync(AppUser user)
    {
        var now = time.GetUtcNow();
        if (user.EmailConfirmed || user.VerificationEmailSentAt > now - Cooldown)
        {
            return;
        }

        // Sparas före utskicket. Två samtidiga anrop krockar på ConcurrencyStamp, så bara
        // det ena skickar ett mejl.
        user.VerificationEmailSentAt = now;
        if (!(await users.UpdateAsync(user)).Succeeded)
        {
            return;
        }

        var token = await users.GenerateEmailConfirmationTokenAsync(user);
        var url = QueryHelpers.AddQueryString(
            $"{settings.Value.WebUrl.TrimEnd('/')}/verify-email",
            new Dictionary<string, string?>
            {
                ["userId"] = user.Id.ToString(),
                ["token"] = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token)),
            });
        var htmlUrl = WebUtility.HtmlEncode(url);
        const string NotYou = "Har du inte skapat ett konto? Då kan du strunta i mejlet.";

        var queued = queue.TryEnqueue(new EmailMessage(
            user.Email!,
            "Bekräfta din e-postadress — Näthänget",
            $"Öppna länken för att bekräfta din e-postadress:\n\n{url}\n\n{NotYou}",
            $"<p>Klicka för att bekräfta din e-postadress:</p><p><a href=\"{htmlUrl}\">{htmlUrl}</a></p><p>{NotYou}</p>"));
        if (!queued)
        {
            logger.LogError("Mejlkön är full – ett verifieringsmejl skickades inte");
        }
    }

    /// <summary>Tillbaka från länkens format. <c>null</c> om den är trasig.</summary>
    public static string? DecodeToken(string token)
    {
        try
        {
            return Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token));
        }
        catch (FormatException)
        {
            return null;
        }
    }
}
