using System.ComponentModel.DataAnnotations;

namespace Nathanget.Api.Features.Auth;

public sealed class AuthSettings
{
    public const string Section = "Auth";

    /// <summary>
    /// Webbens adress, som verifieringslänken pekar på. Kommer från inställningarna och aldrig
    /// från anropet (Host-headern eller en callbackURL), annars kan någon annan styra länken.
    /// </summary>
    [Required(ErrorMessage = "Auth:WebUrl saknas – webbens adress, t.ex. https://exempel.se.")]
    [Url(ErrorMessage = "Auth:WebUrl måste vara en URL.")]
    public string WebUrl { get; set; } = "";

    /// <summary>En sida på webben, till exempel <c>/login</c>.</summary>
    public string WebPage(string path) => WebUrl.TrimEnd('/') + path;
}
