using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Nathanget.Api.Rules;

/// <summary>Rå input från klienten. Allt kan saknas eller vara fel.</summary>
public sealed record RegistrationInput(
    string? Username,
    string? FirstName,
    string? Email,
    string? Password,
    string? BirthDate,
    string? SexAssignedAtBirth,
    bool AcceptTerms);

/// <summary>Kontrollerad och städad input.</summary>
public sealed record ValidRegistration(
    string Username,
    string? FirstName,
    string Email,
    string Password,
    DateOnly BirthDate,
    string SexAssignedAtBirth);

/// <summary>
/// Serverns kontroll av ett nytt konto. Klientvalidering går att kringgå, så det här är
/// sista ordet. Samma feltexter som i <c>packages/api-client/src/messages.ts</c>.
/// Rena regler: ingen databas, HttpContext eller konfiguration (se RegistrationRulesTests).
/// </summary>
public static partial class RegistrationRules
{
    /// <summary>
    /// Städar (trim, gemener i e-post) och kontrollerar. Vid <c>false</c> innehåller
    /// <paramref name="error"/> det första felet, i samma ordning som reglerna nedan.
    /// </summary>
    public static bool TryValidate(
        RegistrationInput input,
        DateOnly today,
        [NotNullWhen(true)] out ValidRegistration? valid,
        [NotNullWhen(false)] out string? error)
    {
        valid = null;

        var username = input.Username?.Trim() ?? "";
        var firstName = input.FirstName?.Trim() ?? "";
        var email = NormalizeEmail(input.Email);
        var password = input.Password ?? "";
        var sex = input.SexAssignedAtBirth ?? "";
        var birthDateError = BirthDateError(input.BirthDate, today, out var birthDate);

        error = NewUsernameError(username)
            ?? FirstNameError(firstName)
            ?? (IsEmail(email) ? null : "Ogiltig e-postadress")
            ?? PasswordError(password)
            ?? birthDateError
            ?? (UserLimits.SexAssignedAtBirthValues.Contains(sex) ? null : "Välj ett alternativ")
            ?? (input.AcceptTerms ? null : "Du måste godkänna villkoren och integritetspolicyn");

        if (error is not null)
        {
            return false;
        }

        valid = new ValidRegistration(
            username,
            firstName.Length == 0 ? null : firstName,
            email,
            password,
            birthDate,
            sex);
        return true;
    }

    public static string NormalizeEmail(string? email) => email?.Trim().ToLowerInvariant() ?? "";

    public static bool IsEmail(string email) =>
        email.Length <= UserLimits.MaxEmailLength && EmailPattern().IsMatch(email);

    public static bool IsUsername(string username) => UsernameError(username) is null;

    /// <summary>Felet för ett smeknamn till ett nytt konto, eller <c>null</c> om det går att använda.</summary>
    public static string? NewUsernameError(string username) =>
        UsernameError(username)
            ?? (IsReserved(username) ? "Smeknamnet går inte att använda. Välj ett annat." : null);

    /// <summary>Kontrolleras bara för nya konton, inte i <see cref="IsUsername"/> (inloggning och profiler).</summary>
    private static bool IsReserved(string username)
    {
        var letters = string.Concat(username.Where(char.IsAsciiLetter)).ToLowerInvariant();
        return letters.Contains(UserLimits.ServiceName)
            || UserLimits.ReservedUsernames.Contains(letters)
            // Bara skiljetecken: "/users/.." blir en annan adress i webbläsaren.
            || !username.Any(char.IsAsciiLetterOrDigit);
    }

    private static string? FirstNameError(string firstName) =>
        firstName.Length > UserLimits.MaxFirstNameLength
            ? $"Förnamnet får vara högst {UserLimits.MaxFirstNameLength} tecken"
            // PostgreSQL kan inte spara NUL-tecken i text (skulle annars ge 500).
            : firstName.Contains('\0') ? "Ogiltig data" : null;

    private static string? UsernameError(string username) => username switch
    {
        { Length: < UserLimits.MinUsernameLength } =>
            $"Smeknamnet måste vara minst {UserLimits.MinUsernameLength} tecken",
        { Length: > UserLimits.MaxUsernameLength } =>
            $"Smeknamnet får vara högst {UserLimits.MaxUsernameLength} tecken",
        _ when username.EndsWith('\n') || !UsernamePattern().IsMatch(username) => "Endast bokstäver, siffror samt . _ -",
        _ => null,
    };

    /// <summary>Felet när det nuvarande lösenordet saknas vid byte av lösenord, eller <c>null</c>.</summary>
    /// <remarks>Bara att det finns: om det stämmer avgör Identity.</remarks>
    public static string? CurrentPasswordError(string? password) =>
        string.IsNullOrEmpty(password) ? "Ange ditt nuvarande lösenord" : null;

    /// <summary>Felet för ett nytt lösenord (registrering, återställning, byte), eller <c>null</c>.</summary>
    public static string? PasswordError(string password) => password.Length switch
    {
        < UserLimits.MinPasswordLength => $"Lösenordet måste vara minst {UserLimits.MinPasswordLength} tecken",
        > UserLimits.MaxPasswordLength => $"Lösenordet får vara högst {UserLimits.MaxPasswordLength} tecken",
        _ => null,
    };

    private static string? BirthDateError(string? value, DateOnly today, out DateOnly birthDate)
    {
        // Exakt YYYY-MM-DD. Datum som inte finns (2010-02-30) nekas också.
        if (!DateOnly.TryParseExact(
                value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out birthDate))
        {
            return "Ange ett giltigt datum";
        }
        if (birthDate > today)
        {
            return "Datumet kan inte vara i framtiden";
        }
        return Age.IsOldEnough(birthDate, today)
            ? null
            : $"Du måste vara minst {UserLimits.MinAge} år för att gå med";
    }

    // ECMAScript: samma tolkning av mönstret som i webbläsaren.
    [GeneratedRegex(UserLimits.UsernamePattern, RegexOptions.ECMAScript)]
    private static partial Regex UsernamePattern();

    // \z i stället för $: i .NET matchar $ även före en avslutande radbrytning.
    // Samma mönster som z.email() i zod 4.
    [GeneratedRegex(@"^(?!\.)(?!.*\.\.)[A-Za-z0-9_'+\-.]*[A-Za-z0-9_+-]@([A-Za-z0-9][A-Za-z0-9\-]*\.)+[A-Za-z]{2,}\z")]
    private static partial Regex EmailPattern();
}
