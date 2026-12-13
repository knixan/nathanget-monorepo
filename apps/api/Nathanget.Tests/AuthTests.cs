using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Nathanget.Api.Features.Auth;

namespace Nathanget.Tests;

/// <summary>Registrering, verifiering och inloggning mot en riktig PostgreSQL.</summary>
[Collection(DatabaseCollection.Name)]
public class AuthTests(DatabaseApiFactory factory)
{
    private const string WrongCredentials = "Fel uppgifter. Kontrollera e-post/smeknamn och lösenord.";
    private const string InvalidLink = "Länken är ogiltig eller har gått ut. Begär en ny.";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // --- Registrering ---

    [Fact]
    public async Task Registrering_sparar_kontot_overifierat_med_hashat_lösenord()
    {
        var user = TestUser.New();
        await user.RegisterAsync(factory.CreateBrowser());

        var saved = await factory.WithDb(db => db.Users.SingleAsync(u => u.Email == user.Email, Ct));
        Assert.False(saved.EmailConfirmed);
        Assert.Equal(user.Username, saved.UserName);
        Assert.Equal(new DateOnly(2005, 3, 4), saved.BirthDate);
        Assert.Equal("kille", saved.SexAssignedAtBirth);
        Assert.True(DateTimeOffset.UtcNow - saved.TermsAcceptedAt < TimeSpan.FromMinutes(1));
        Assert.DoesNotContain(user.Password, saved.PasswordHash);
    }

    [Fact]
    public async Task Servern_nekar_den_som_är_under_13_och_sparar_inget()
    {
        var user = TestUser.New();
        var twelve = DateOnly.FromDateTime(DateTime.UtcNow).AddYears(-13).AddDays(2).ToString("yyyy-MM-dd");

        var res = await factory.CreateBrowser().PostAsJsonAsync(
            "/auth/register", user.RegisterRequest with { BirthDate = twelve }, Ct);

        await res.ShouldBeErrorAsync(HttpStatusCode.BadRequest, "Du måste vara minst 13 år för att gå med");
        Assert.False(await factory.WithDb(db => db.Users.AnyAsync(u => u.Email == user.Email, Ct)));
    }

    [Fact]
    public async Task Villkoren_måste_vara_godkända()
    {
        var user = TestUser.New();
        var r = user.RegisterRequest;

        var res = await factory.CreateBrowser().PostAsJsonAsync(
            "/auth/register",
            new { r.Username, r.Email, r.Password, r.BirthDate, r.SexAssignedAtBirth },
            Ct);

        // Ett saknat fält får aldrig tolkas som ett ja.
        await res.ShouldBeErrorAsync(HttpStatusCode.BadRequest, "Ogiltig förfrågan");

        res = await factory.CreateBrowser().PostAsJsonAsync("/auth/register", r with { AcceptTerms = false }, Ct);
        await res.ShouldBeErrorAsync(
            HttpStatusCode.BadRequest, "Du måste godkänna villkoren och integritetspolicyn");
    }

    [Fact]
    public async Task Upptaget_smeknamn_ger_409_oavsett_stora_och_små_bokstäver()
    {
        var first = TestUser.New();
        var client = factory.CreateBrowser();
        await first.RegisterAsync(client);

        var res = await client.PostAsJsonAsync(
            "/auth/register",
            TestUser.New().RegisterRequest with { Username = first.Username.ToUpperInvariant() },
            Ct);

        await res.ShouldBeErrorAsync(HttpStatusCode.Conflict, "Smeknamnet är upptaget. Välj ett annat.");
    }

    [Fact]
    public async Task Registrering_avslöjar_inte_att_eposten_redan_har_ett_konto()
    {
        var first = TestUser.New();
        var client = factory.CreateBrowser();
        await first.RegisterAsync(client);
        var second = TestUser.New() with { Email = first.Email.ToUpperInvariant() };

        // Samma svar som för ett nytt konto …
        await second.RegisterAsync(client);

        // … men inget konto skapades och det första är orört.
        var saved = await factory.WithDb(db => db.Users.SingleAsync(u => u.Email == first.Email, Ct));
        Assert.Equal(first.Username, saved.UserName);
        Assert.False(await factory.WithDb(db => db.Users.AnyAsync(u => u.UserName == second.Username, Ct)));
    }

    [Fact]
    public async Task Samtidiga_registreringar_med_samma_epost_ger_bara_ett_konto()
    {
        var email = TestUser.New().Email;

        var responses = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ =>
            factory.CreateBrowser().PostAsJsonAsync(
                "/auth/register", (TestUser.New() with { Email = email }).RegisterRequest, Ct)));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.NoContent, r.StatusCode));
        Assert.Equal(1, await factory.WithDb(db => db.Users.CountAsync(u => u.Email == email, Ct)));
    }

    [Fact]
    public async Task Trasig_json_ger_400_med_felmeddelande()
    {
        var res = await factory.CreateBrowser().PostAsync(
            "/auth/register",
            new StringContent("{ trasig", System.Text.Encoding.UTF8, "application/json"),
            Ct);

        await res.ShouldBeErrorAsync(HttpStatusCode.BadRequest, "Ogiltig förfrågan");
    }

    // --- Verifiering ---

    [Fact]
    public async Task Inloggning_kräver_verifierad_epost()
    {
        var user = TestUser.New();
        var client = factory.CreateBrowser();
        await user.RegisterAsync(client);

        var res = await user.LoginAsync(client);

        await res.ShouldBeErrorAsync(HttpStatusCode.Forbidden, "Din e-post är inte bekräftad än");
        Assert.False(res.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task Overifierat_konto_avslöjas_inte_utan_rätt_lösenord()
    {
        var user = TestUser.New();
        var client = factory.CreateBrowser();
        await user.RegisterAsync(client);

        var res = await user.LoginAsync(client, password: "fel-lösenord");

        await res.ShouldBeErrorAsync(HttpStatusCode.Unauthorized, WrongCredentials);
    }

    [Fact]
    public async Task Länken_verifierar_och_loggar_in_men_bara_första_gången()
    {
        var user = TestUser.New();
        var client = factory.CreateBrowser();
        await user.RegisterAsync(client);
        var verification = await user.GetVerificationAsync(factory);

        var first = await client.PostAsJsonAsync("/auth/verify-email", verification, Ct);
        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/auth/session", Ct)).StatusCode);

        // Den som hittar mejlet senare blir inte inloggad.
        var stranger = factory.CreateBrowser();
        var second = await stranger.PostAsJsonAsync("/auth/verify-email", verification, Ct);
        Assert.Equal(HttpStatusCode.NoContent, second.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await stranger.GetAsync("/auth/session", Ct)).StatusCode);
    }

    [Fact]
    public async Task Länken_gäller_bara_kontot_den_skickades_till()
    {
        var mine = TestUser.New();
        var other = TestUser.New();
        var client = factory.CreateBrowser();
        await mine.RegisterAsync(client);
        await other.RegisterAsync(client);
        var myLink = await mine.GetVerificationAsync(factory);
        var otherLink = await other.GetVerificationAsync(factory);

        var res = await client.PostAsJsonAsync(
            "/auth/verify-email", myLink with { UserId = otherLink.UserId }, Ct);

        await res.ShouldBeErrorAsync(HttpStatusCode.BadRequest, InvalidLink);
    }

    [Theory]
    [InlineData("", "")]
    [InlineData("inte-ett-id", "abc")]
    [InlineData("00000000-0000-0000-0000-000000000000", "%%%")]
    public async Task Trasig_länk_ger_400(string userId, string token)
    {
        var res = await factory.CreateBrowser().PostAsJsonAsync(
            "/auth/verify-email", new VerifyEmailRequest(userId, token), Ct);

        await res.ShouldBeErrorAsync(HttpStatusCode.BadRequest, InvalidLink);
    }

    [Fact]
    public async Task Ny_länk_ger_samma_svar_för_okänd_adress_och_har_en_spärrtid()
    {
        var user = TestUser.New();
        var client = factory.CreateBrowser();
        await user.RegisterAsync(client);
        await factory.Emails.WaitForAsync(user.Email);

        Assert.Equal(HttpStatusCode.NoContent, (await Resend(client, TestUser.New().Email)).StatusCode);
        // Direkt efter det första mejlet: samma svar, men inget nytt mejl.
        Assert.Equal(HttpStatusCode.NoContent, (await Resend(client, user.Email)).StatusCode);

        // När spärrtiden har gått skickas ett nytt, och den länken fungerar.
        await factory.WithDb(db => db.Users
            .Where(u => u.Email == user.Email)
            .ExecuteUpdateAsync(
                s => s.SetProperty(u => u.VerificationEmailSentAt, DateTimeOffset.UtcNow.AddMinutes(-2)), Ct));
        Assert.Equal(HttpStatusCode.NoContent, (await Resend(client, user.Email)).StatusCode);
        var link = await user.GetVerificationAsync(factory, number: 2);
        Assert.Equal(
            HttpStatusCode.NoContent,
            (await client.PostAsJsonAsync("/auth/verify-email", link, Ct)).StatusCode);
        Assert.Equal(2, factory.Emails.SentTo(user.Email).Count);
    }

    private static Task<HttpResponseMessage> Resend(HttpClient client, string email) =>
        client.PostAsJsonAsync("/auth/resend-verification", new ResendVerificationRequest(email), Ct);

    // --- Inloggning ---

    [Fact]
    public async Task Loggar_in_med_epost_eller_smeknamn_och_loggar_ut()
    {
        var user = TestUser.New();
        await user.RegisterAndVerifyAsync(factory, factory.CreateBrowser());

        foreach (var identifier in new[] { user.Email.ToUpperInvariant(), $" {user.Username.ToLowerInvariant()} " })
        {
            var client = factory.CreateBrowser();
            Assert.Equal(HttpStatusCode.OK, (await user.LoginAsync(client, identifier)).StatusCode);

            var session = await client.GetFromJsonAsync<SessionResponse>("/auth/session", Ct);
            Assert.Equal(user.Username, session?.DisplayUsername);
            Assert.Equal(user.Username.ToLowerInvariant(), session?.Username);

            Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsync("/auth/logout", null, Ct)).StatusCode);
            await (await client.GetAsync("/auth/session", Ct))
                .ShouldBeErrorAsync(HttpStatusCode.Unauthorized, "Inte inloggad");
        }
    }

    [Fact]
    public async Task Cookien_är_HttpOnly_Secure_och_SameSite_Strict()
    {
        var user = TestUser.New();
        var client = factory.CreateBrowser();
        await user.RegisterAndVerifyAsync(factory, client);

        var res = await user.LoginAsync(client);

        var cookie = res.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("__Host-nathanget="));
        Assert.Contains("; httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("; secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("; samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("; path=/;", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("domain=", cookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Fel_lösenord_och_okänt_konto_ger_samma_svar()
    {
        var user = TestUser.New();
        var client = factory.CreateBrowser();
        await user.RegisterAndVerifyAsync(factory, client);

        await (await user.LoginAsync(client, password: "fel-lösenord"))
            .ShouldBeErrorAsync(HttpStatusCode.Unauthorized, WrongCredentials);
        foreach (var unknown in new[] { TestUser.New().Email, TestUser.New().Username, "kalle\0", "kalle\0@example.com" })
        {
            await (await user.LoginAsync(client, unknown))
                .ShouldBeErrorAsync(HttpStatusCode.Unauthorized, WrongCredentials);
        }
    }

    [Fact]
    public async Task Tio_felaktiga_försök_låser_kontot_med_samma_svar()
    {
        var user = TestUser.New();
        await user.RegisterAndVerifyAsync(factory, factory.CreateBrowser());
        var attacker = factory.CreateBrowser();

        for (var i = 0; i < 10; i++)
        {
            await user.LoginAsync(attacker, password: "fel-lösenord");
        }

        await (await user.LoginAsync(attacker))
            .ShouldBeErrorAsync(HttpStatusCode.Unauthorized, WrongCredentials);
    }

    [Fact]
    public async Task För_många_inloggningsförsök_från_samma_IP_ger_429()
    {
        var client = factory.CreateBrowser();
        var request = new LoginRequest("", "");

        for (var i = 0; i < 20; i++)
        {
            var ok = await client.PostAsJsonAsync("/auth/login", request, Ct);
            Assert.Equal(HttpStatusCode.BadRequest, ok.StatusCode);
        }

        Assert.Equal(
            HttpStatusCode.TooManyRequests,
            (await client.PostAsJsonAsync("/auth/login", request, Ct)).StatusCode);
    }

    [Fact]
    public async Task Sessionen_innehåller_bara_det_klienten_behöver()
    {
        var user = TestUser.New();
        var client = factory.CreateBrowser();
        await user.RegisterAndVerifyAsync(factory, client);

        var json = await client.GetFromJsonAsync<Dictionary<string, object?>>("/auth/session", Ct);

        Assert.Equal(["displayUsername", "firstName", "id", "username"], json!.Keys.Order());
    }
}
