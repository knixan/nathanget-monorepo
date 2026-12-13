using Nathanget.Api.Rules;

namespace Nathanget.Tests;

/// <summary>Motsvarar profileSchema-testerna i shared-types.</summary>
public class ProfileRulesTests
{
    private static readonly ProfileInput Tom = new("", "", "", "", "", "", "", "", []);

    private static string? Fel(ProfileInput input) =>
        ProfileRules.TryValidate(input, out _, out var error) ? null : error;

    [Fact]
    public void Tomma_fält_blir_null()
    {
        Assert.True(ProfileRules.TryValidate(Tom with { City = "   " }, out var valid, out _));
        Assert.Null(valid.Avatar);
        Assert.Null(valid.City);
        Assert.Null(valid.Bio);
        Assert.Empty(valid.Interests);
    }

    [Fact]
    public void Städar_text_och_tar_bort_dubbletter_bland_intressen()
    {
        var input = Tom with { City = " Umeå ", Interests = ["Skate", " skate ", "Musik"] };

        Assert.True(ProfileRules.TryValidate(input, out var valid, out _));
        Assert.Equal("Umeå", valid.City);
        Assert.Equal(["Skate", "Musik"], valid.Interests);
    }

    [Fact]
    public void Godkänner_bara_kända_profilbilder_och_län()
    {
        Assert.Null(Fel(Tom with { Avatar = "profil1", County = "Skåne län" }));
        Assert.Equal("Ogiltig profilbild", Fel(Tom with { Avatar = "https://example.com/bild.png" }));
        Assert.Equal("Välj ett giltigt län", Fel(Tom with { County = "Atlantis län" }));
    }

    [Fact]
    public void Text_har_maxlängder()
    {
        Assert.Null(Fel(Tom with { Bio = new string('a', 500), City = new string('a', 60) }));
        Assert.Equal("Om mig får vara högst 500 tecken", Fel(Tom with { Bio = new string('a', 501) }));
        Assert.Equal("Orten får vara högst 60 tecken", Fel(Tom with { City = new string('a', 61) }));
        Assert.Equal("Max 120 tecken", Fel(Tom with { FavoriteGames = new string('a', 121) }));
    }

    [Fact]
    public void Intressen_har_gränser()
    {
        var femton = Enumerable.Range(1, 15).Select(i => $"Intresse {i}").ToArray();

        Assert.Null(Fel(Tom with { Interests = femton }));
        Assert.Equal("Max 15 intressen", Fel(Tom with { Interests = [.. femton, "Ett till"] }));
        Assert.Equal("Tomt intresse", Fel(Tom with { Interests = [" "] }));
        Assert.Equal("Max 30 tecken per intresse", Fel(Tom with { Interests = [new string('a', 31)] }));
    }

    [Fact]
    public void Nekar_saknade_fält_och_NUL_tecken()
    {
        Assert.Equal("Ogiltig data", Fel(Tom with { Bio = null }));
        Assert.Equal("Ogiltig data", Fel(Tom with { Interests = null }));
        Assert.Equal("Ogiltig data", Fel(Tom with { Interests = [null] }));
        Assert.Equal("Ogiltig data", Fel(Tom with { Bio = "hej\0" }));
    }
}
