using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;

namespace Nathanget.Api.Features.Auth;

/// <summary>
/// Länken i mejlet för att välja ett nytt lösenord. Identitys token (med tid, användarens id och
/// SecurityStamp) avgör om länken gäller. Här packas den ihop med användarens id i en enda
/// krypterad sträng, så att adressen inte visar id:t och inget annat som servern har signerat
/// går att använda som länk.
/// </summary>
public sealed class PasswordResetLink(IDataProtectionProvider provider, IOptions<AuthSettings> settings)
{
    private readonly IDataProtector _protector = provider.CreateProtector("Nathanget.ResetPassword.v1");

    public string Create(Guid userId, string identityToken) => QueryHelpers.AddQueryString(
        settings.Value.WebPage("/reset-password"), "token", _protector.Protect($"{userId}:{identityToken}"));

    /// <summary>Användarens id och Identitys token, eller <c>null</c> om servern inte har skapat länken.</summary>
    public (Guid UserId, string IdentityToken)? Read(string token)
    {
        try
        {
            var value = _protector.Unprotect(token);
            var separator = value.IndexOf(':');
            return separator > 0 && Guid.TryParse(value.AsSpan(0, separator), out var userId)
                ? (userId, value[(separator + 1)..])
                : null;
        }
        catch (CryptographicException)
        {
            return null;
        }
    }
}
