using Nathanget.Api.Rules;

namespace Nathanget.Tests;

/// <summary>Reglerna för registrering: ålder, smeknamn, lösenord och villkor.</summary>
public class RegistrationRulesTests
{
    // Fast "idag" så att testerna inte slutar fungera när åren går.
    private static readonly DateOnly Today = new(2026, 9, 1);

    private static readonly RegistrationInput Giltig = new(
        Username: "Kalle_2011",
        FirstName: "Kalle",
        Email: "kalle@example.com",
        Password: "hemligt123",
        BirthDate: "2005-01-01",
        SexAssignedAtBirth: "kille",
        AcceptTerms: true);

    private static string? Fel(RegistrationInput input) =>
        RegistrationRules.TryValidate(input, Today, out _, out var error) ? null : error;

    [Fact]
    public void Godkänner_och_städar_giltig_input()
    {
        var input = Giltig with { Username = " Kalle_2011 ", FirstName = "  ", Email = " Kalle@Example.COM " };

        Assert.True(RegistrationRules.TryValidate(input, Today, out var valid, out _));
        Assert.Equal("Kalle_2011", valid.Username);
        Assert.Null(valid.FirstName);
        Assert.Equal("kalle@example.com", valid.Email);
        Assert.Equal(new DateOnly(2005, 1, 1), valid.BirthDate);
    }

    [Theory]
    [InlineData(null, "Smeknamnet måste vara minst 2 tecken")]
    [InlineData(" k ", "Smeknamnet måste vara minst 2 tecken")]
    [InlineData("kalle anka", "Endast bokstäver, siffror samt . _ -")]
    [InlineData("kalle@anka", "Endast bokstäver, siffror samt . _ -")]
    [InlineData("kаlle", "Endast bokstäver, siffror samt . _ -")] // kyrilliskt а
    public void Nekar_ogiltiga_smeknamn(string? username, string expected) =>
        Assert.Equal(expected, Fel(Giltig with { Username = username }));

    [Theory]
    [InlineData("admin")]
    [InlineData("Admin_1")]
    [InlineData("M.o.d.e.r.a.t.o.r")]
    [InlineData("Nathanget_support")]
    [InlineData("support")]
    [InlineData("redigera")] // krockar med sidan /profil/redigera
    [InlineData("..")] // /users/.. är en annan adress
    [InlineData("_-_")]
    public void Nekar_smeknamn_som_låtsas_vara_personal_eller_krockar_med_en_sida(string username) =>
        Assert.Equal("Smeknamnet går inte att använda. Välj ett annat.", Fel(Giltig with { Username = username }));

    [Theory]
    [InlineData("badminton")]
    [InlineData("modig")]
    [InlineData("1337")]
    [InlineData("Supporter_AIK")]
    public void Godkänner_smeknamn_som_bara_liknar_de_spärrade(string username) =>
        Assert.Null(Fel(Giltig with { Username = username }));

    [Fact]
    public void Smeknamn_och_förnamn_har_en_maxlängd()
    {
        Assert.Null(Fel(Giltig with { Username = new string('a', 30), FirstName = new string('a', 50) }));
        Assert.Equal("Smeknamnet får vara högst 30 tecken", Fel(Giltig with { Username = new string('a', 31) }));
        Assert.Equal("Förnamnet får vara högst 50 tecken", Fel(Giltig with { FirstName = new string('a', 51) }));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("kalle")]
    [InlineData("kalle@")]
    [InlineData("kalle@example")]
    [InlineData("Kalle <kalle@example.com>")]
    [InlineData("kalle@example.com\r\nBcc: alla@example.com")]
    public void Nekar_ogiltig_epost(string? email) =>
        Assert.Equal("Ogiltig e-postadress", Fel(Giltig with { Email = email }));

    [Fact]
    public void Lösenordet_måste_vara_8_till_128_tecken()
    {
        Assert.Equal("Lösenordet måste vara minst 8 tecken", Fel(Giltig with { Password = null }));
        Assert.Equal("Lösenordet måste vara minst 8 tecken", Fel(Giltig with { Password = "1234567" }));
        Assert.Null(Fel(Giltig with { Password = new string('a', 128) }));
        Assert.Equal("Lösenordet får vara högst 128 tecken", Fel(Giltig with { Password = new string('a', 129) }));
    }

    [Fact]
    public void Nytt_lösenord_vid_byte_följer_samma_regel_som_registreringen()
    {
        Assert.Equal("Lösenordet måste vara minst 8 tecken", RegistrationRules.PasswordError("1234567"));
        Assert.Null(RegistrationRules.PasswordError("12345678"));
        Assert.Equal("Lösenordet får vara högst 128 tecken", RegistrationRules.PasswordError(new string('a', 129)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Nuvarande_lösenord_måste_finnas_vid_byte(string? password)
    {
        Assert.Equal("Ange ditt nuvarande lösenord", RegistrationRules.CurrentPasswordError(password));
    }

    [Fact]
    public void Nuvarande_lösenord_kontrolleras_bara_att_det_finns()
    {
        // Om det stämmer avgör Identity, så även blanksteg räknas som ett lösenord.
        Assert.Null(RegistrationRules.CurrentPasswordError(" "));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("igår")]
    [InlineData("2005-02-30")]
    [InlineData("2005-1-1")]
    [InlineData("2005-01-01T00:00:00Z")]
    public void Nekar_saknat_eller_ogiltigt_födelsedatum(string? birthDate) =>
        Assert.Equal("Ange ett giltigt datum", Fel(Giltig with { BirthDate = birthDate }));

    [Fact]
    public void Nekar_födelsedatum_i_framtiden() =>
        Assert.Equal("Datumet kan inte vara i framtiden", Fel(Giltig with { BirthDate = "2026-09-02" }));

    [Fact]
    public void Släpper_in_den_som_fyller_13_idag_men_inte_dagen_innan()
    {
        Assert.Null(Fel(Giltig with { BirthDate = "2013-09-01" }));
        Assert.Equal("Du måste vara minst 13 år för att gå med", Fel(Giltig with { BirthDate = "2013-09-02" }));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("annat")]
    [InlineData("Tjej")]
    public void Nekar_värden_för_kön_vid_födsel_som_inte_finns_i_listan(string? sex) =>
        Assert.Equal("Välj ett alternativ", Fel(Giltig with { SexAssignedAtBirth = sex }));

    // Nytt smeknamn när man bekräftar e-posten och det man valde hann tas av någon annan (#58).
    [Theory]
    [InlineData("k", "Smeknamnet måste vara minst 2 tecken")]
    [InlineData("kalle anka", "Endast bokstäver, siffror samt . _ -")]
    [InlineData("admin", "Smeknamnet går inte att använda. Välj ett annat.")]
    [InlineData("Nathanget_kalle", "Smeknamnet går inte att använda. Välj ett annat.")]
    [InlineData("..", "Smeknamnet går inte att använda. Välj ett annat.")]
    public void Nytt_smeknamn_vid_bekräftelsen_följer_samma_regler(string username, string expected) =>
        Assert.Equal(expected, RegistrationRules.NewUsernameError(username));

    [Fact]
    public void Godkänner_giltigt_nytt_smeknamn_vid_bekräftelsen() =>
        Assert.Null(RegistrationRules.NewUsernameError("Kalle_2011"));

    [Fact]
    public void Kräver_att_villkoren_är_godkända() =>
        Assert.Equal(
            "Du måste godkänna villkoren och integritetspolicyn",
            Fel(Giltig with { AcceptTerms = false }));

    [Theory]
    [InlineData("2010-09-01", 16)] // fyller år idag
    [InlineData("2010-09-02", 15)] // fyller år imorgon
    [InlineData("2010-12-31", 15)]
    [InlineData("2010-01-31", 16)]
    public void Räknar_ålder_på_kalenderdatum(string birthDate, int expected) =>
        Assert.Equal(expected, Age.Calculate(DateOnly.Parse(birthDate), Today));

    [Fact]
    public void Född_29_februari_fyller_år_1_mars_när_det_inte_är_skottår()
    {
        var birthDate = new DateOnly(2012, 2, 29);

        Assert.Equal(12, Age.Calculate(birthDate, new DateOnly(2025, 2, 28)));
        Assert.Equal(13, Age.Calculate(birthDate, new DateOnly(2025, 3, 1)));
    }
}
