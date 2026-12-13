using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Nathanget.Api.Features.Profiles;

namespace Nathanget.Tests;

/// <summary>Profil-endpoints: samma kontrakt som Hono, och inget privat läcker.</summary>
[Collection(DatabaseCollection.Name)]
public class ProfileTests(DatabaseApiFactory factory)
{
    private static readonly UpdateProfileRequest Profil = new(
        Avatar: "profil1",
        City: " Umeå ",
        County: "Västerbottens län",
        Bio: "Gillar skate",
        FavoriteMusic: "Robyn",
        FavoriteMovies: "",
        FavoriteBooks: "",
        FavoriteGames: "Minecraft",
        Interests: ["Skate", "skate", "Musik"]);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<(TestUser User, HttpClient Client)> InloggadAsync()
    {
        var user = TestUser.New();
        var client = factory.CreateBrowser();
        await user.RegisterAndVerifyAsync(factory, client);
        return (user, client);
    }

    [Theory]
    [InlineData("GET", "/me/profile")]
    [InlineData("PATCH", "/me/profile")]
    [InlineData("GET", "/users/kalle")]
    public async Task Kräver_inloggning(string method, string path)
    {
        var request = new HttpRequestMessage(new HttpMethod(method), path)
        {
            Content = method == "PATCH" ? JsonContent.Create(Profil) : null,
        };

        var res = await factory.CreateBrowser().SendAsync(request, Ct);

        await res.ShouldBeErrorAsync(HttpStatusCode.Unauthorized, "Inte inloggad");
    }

    [Fact]
    public async Task Ny_användare_har_en_tom_profil()
    {
        var (user, client) = await InloggadAsync();

        var profile = await client.GetFromJsonAsync<OwnProfileResponse>("/me/profile", Ct);

        Assert.Equal(user.Username, profile!.DisplayUsername);
        Assert.Equal(user.Username.ToLowerInvariant(), profile.Username);
        Assert.Equal("Kalle", profile.FirstName);
        Assert.Null(profile.Bio);
        Assert.Empty(profile.Interests);
    }

    [Fact]
    public async Task Sparar_profilen_och_svarar_med_den_städade_versionen()
    {
        var (_, client) = await InloggadAsync();

        var res = await client.PatchAsJsonAsync("/me/profile", Profil, Ct);

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var saved = await client.GetFromJsonAsync<OwnProfileResponse>("/me/profile", Ct);
        Assert.Equal("Umeå", saved!.City);
        Assert.Equal("profil1", saved.Avatar);
        Assert.Null(saved.FavoriteMovies);
        Assert.Equal(["Skate", "Musik"], saved.Interests);
    }

    [Fact]
    public async Task Ogiltig_profil_ger_400_och_ändrar_inget()
    {
        var (_, client) = await InloggadAsync();
        await client.PatchAsJsonAsync("/me/profile", Profil, Ct);

        var res = await client.PatchAsJsonAsync("/me/profile", Profil with { Bio = new string('a', 501) }, Ct);

        await res.ShouldBeErrorAsync(HttpStatusCode.BadRequest, "Om mig får vara högst 500 tecken");
        var saved = await client.GetFromJsonAsync<OwnProfileResponse>("/me/profile", Ct);
        Assert.Equal("Gillar skate", saved!.Bio);
    }

    [Fact]
    public async Task Det_går_inte_att_ändra_någon_annans_profil_eller_skyddade_fält()
    {
        var (victim, _) = await InloggadAsync();
        var victimId = await factory.WithDb(db =>
            db.Users.Where(u => u.Email == victim.Email).Select(u => u.Id).SingleAsync(Ct));
        var (attacker, client) = await InloggadAsync();

        // Extra fält i body ignoreras: id:t kommer från inloggningen.
        var body = JsonSerializer.SerializeToNode(Profil, JsonSerializerOptions.Web)!.AsObject();
        body["id"] = victimId.ToString();
        body["userId"] = victimId.ToString();
        body["birthDate"] = "1990-01-01";
        body["username"] = "hackad";
        var res = await client.PatchAsJsonAsync("/me/profile", body, Ct);

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var users = await factory.WithDb(db => db.Users
            .Where(u => u.Email == victim.Email || u.Email == attacker.Email)
            .ToDictionaryAsync(u => u.Email!, Ct));
        Assert.Null(users[victim.Email].Bio);
        Assert.Equal("Gillar skate", users[attacker.Email].Bio);
        Assert.Equal(attacker.Username, users[attacker.Email].UserName);
        Assert.Equal(new DateOnly(2005, 3, 4), users[attacker.Email].BirthDate);
    }

    [Fact]
    public async Task Andras_profil_visar_ålder_men_läcker_inga_privata_fält()
    {
        var (user, client) = await InloggadAsync();
        await client.PatchAsJsonAsync("/me/profile", Profil, Ct);
        var (_, other) = await InloggadAsync();

        var res = await other.GetAsync($"/users/{user.Username.ToUpperInvariant()}", Ct);

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var text = await res.Content.ReadAsStringAsync(Ct);
        var fields = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(text)!;
        // Exakt lista: ett nytt fält i svaret måste vara ett medvetet val.
        Assert.Equal(
            [
                "age", "avatar", "bio", "city", "county", "createdAt", "displayUsername",
                "favoriteBooks", "favoriteGames", "favoriteMovies", "favoriteMusic",
                "firstName", "interests", "username",
            ],
            fields.Keys.Order(StringComparer.Ordinal));
        Assert.InRange(fields["age"].GetInt32(), 21, 120);
        Assert.DoesNotContain(user.Email, text);
        Assert.DoesNotContain("2005-03-04", text);
        Assert.DoesNotContain("kille", text);
    }

    [Theory]
    [InlineData("finns-inte-alls")]
    [InlineData("k")]
    [InlineData("kalle%20anka")]
    public async Task Okänd_användare_ger_404(string username)
    {
        var (_, client) = await InloggadAsync();

        var res = await client.GetAsync($"/users/{username}", Ct);

        await res.ShouldBeErrorAsync(HttpStatusCode.NotFound, "Profilen finns inte");
    }
}
