using Microsoft.AspNetCore.Identity;
using Nathanget.Api.Data;

namespace Nathanget.Api.Features.Auth;

/// <summary>
/// Gör samma tunga hashning som för ett riktigt konto när kontot inte finns. Annars går
/// svaret märkbart fortare, och svarstiden avslöjar vilka adresser som har konton.
/// </summary>
public sealed class DummyPassword
{
    private static readonly AppUser Nobody = new()
    {
        BirthDate = default,
        SexAssignedAtBirth = "",
        TermsAcceptedAt = default,
        CreatedAt = default,
    };

    private string? _hash;

    public void Verify(IPasswordHasher<AppUser> hasher, string password)
    {
        _hash ??= hasher.HashPassword(Nobody, Guid.NewGuid().ToString());
        hasher.VerifyHashedPassword(Nobody, _hash, password);
    }
}
