using System.ComponentModel.DataAnnotations;

namespace Nathanget.Api.Features.Email;

/// <summary>SMTP för utgående mejl. Standard är Gmail med app-lösenord (som i Hono).</summary>
public sealed class EmailSettings
{
    public const string Section = "Email";

    [Required]
    public string Host { get; set; } = "smtp.gmail.com";

    /// <summary>587 = STARTTLS.</summary>
    [Range(1, 65535)]
    public int Port { get; set; } = 587;

    [Required(ErrorMessage = "Email:User saknas – se README.")]
    public string User { get; set; } = "";

    [Required(ErrorMessage = "Email:Password saknas – se README.")]
    public string Password { get; set; } = "";
}
