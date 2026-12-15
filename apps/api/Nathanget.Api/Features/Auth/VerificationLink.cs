using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;

namespace Nathanget.Api.Features.Auth;

/// <summary>
/// Länken i bekräftelsemejlet. Token är registreringens id, krypterat och signerat av servern,
/// så den går inte att gissa och behöver inte sparas. Den loggar inte in någon på egen hand:
/// lösenordet krävs också.
/// </summary>
public sealed class VerificationLink(IDataProtectionProvider provider, IOptions<AuthSettings> settings)
{
    // Ett eget syfte: inget annat som servern har signerat går att använda som länk.
    private readonly IDataProtector _protector = provider.CreateProtector("Nathanget.VerifyEmail.v1");

    public string Create(Guid registrationId) => QueryHelpers.AddQueryString(
        settings.Value.WebPage("/verify-email"), "token", _protector.Protect(registrationId.ToString()));

    /// <summary>Registreringens id, eller <c>null</c> om servern inte har skapat token.</summary>
    public Guid? Read(string token)
    {
        try
        {
            return Guid.Parse(_protector.Unprotect(token));
        }
        catch (CryptographicException)
        {
            return null;
        }
    }
}
