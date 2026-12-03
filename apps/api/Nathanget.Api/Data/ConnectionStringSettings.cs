using System.ComponentModel.DataAnnotations;

namespace Nathanget.Api.Data;

/// <summary>
/// Anslutningen till PostgreSQL. Sätts med user-secrets i dev, miljövariabeln
/// <c>ConnectionStrings__Default</c> i produktion – aldrig i appsettings.json.
/// </summary>
public sealed class ConnectionStringSettings
{
    public const string Section = "ConnectionStrings";

    [Required(ErrorMessage = "ConnectionStrings:Default saknas – sätt den med dotnet user-secrets (se README).")]
    public string Default { get; set; } = "";
}
