using System.Security.Claims;

namespace Nathanget.Api.Features.Auth;

public static class CurrentUser
{
    /// <summary>
    /// Den inloggades id, från den signerade cookien – aldrig från body, query eller route.
    /// Används bara i endpoints med <c>RequireAuthorization()</c>.
    /// </summary>
    public static Guid GetUserId(this ClaimsPrincipal user) =>
        Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("Endpointen saknar RequireAuthorization()."));
}
