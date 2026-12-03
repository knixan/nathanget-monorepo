using System.ComponentModel.DataAnnotations;

namespace Nathanget.Api.Http;

/// <summary>Tillåtna origins för webben och Expo (som CORS_ORIGINS i Hono).</summary>
public sealed class CorsSettings
{
    public const string Section = "Cors";

    [MinLength(1, ErrorMessage = "Cors:Origins måste innehålla minst en origin.")]
    public string[] Origins { get; set; } = [];
}
