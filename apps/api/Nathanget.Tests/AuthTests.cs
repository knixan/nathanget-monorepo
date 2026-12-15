using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nathanget.Api.Features.Auth;

namespace Nathanget.Tests;

/// <summary>Registrering, verifiering och inloggning mot en riktig PostgreSQL.</summary>
[Collection(DatabaseCollection.Name)]
public class AuthTests(DatabaseApiFactory factory)
{
    private const string WrongCredentials = "Fel uppgifter. Kontrollera e-post/smeknamn och lösenord.";
    private const string WrongPassword = "Fel lösenord. Skriv det du valde när du registrerade dig senast.";
    private const string UsernameTaken = "Smeknamnet är upptaget. Välj ett annat.";
    private const string InvalidLink = "Länken är ogiltig eller har gått ut.";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // --- Registrering ---

    [Fact]
    public async Task Registrering_skapar_inget_konto_förrän_eposten_är_bekräftad()
    {
        var user = TestUser.New();
        var client = factory.CreateBrowser();
        await user.RegisterAsync(client);

        Assert.False(await AccountExistsAsync(user));
        var pending = await factory.WithDb(db => db.PendingRegistrations.SingleAsync(p => p.Email == user.Email, Ct));
        Assert.DoesNotContain(user.Password, pending.PasswordHash);

        Assert.Equal(HttpStatusCode.NoContent, (await VerifyAsync(client, await user.GetVerificationAsync(factory))).StatusCode);

        var saved = await factory.WithDb(db => db.Users.SingleAsync(u => u.Email == user.Email, Ct));
        Assert.True(saved.EmailConfirmed);
        Assert.Equal(user.Username, saved.UserName);
        Assert.Equal("Kalle", saved.FirstName);
        Assert.Equal(new DateOnly(2005, 3, 4), saved.BirthDate);
        Assert.Equal("kille", saved.SexAssignedAtBirth);
        Assert.Equal(pending.CreatedAt, saved.TermsAcceptedAt);
        Assert.True(saved.LockoutEnabled);
        Assert.False(await factory.WithDb(db => db.PendingRegistrations.AnyAsync(p => p.Email == user.Email, Ct)));
    }

    [Fact]
    public async Task Servern_nekar_den_som_är_under_13_och_sparar_inget()
    {
        var user = TestUser.New();
        var twelve = DateOnly.FromDateTime(DateTime.UtcNow).AddYears(-13).AddDays(2).ToString("yyyy-MM-dd");

        var res = await factory.CreateBrowser().PostAsJsonAsync(
            "/auth/register", user.RegisterRequest with { BirthDate = twelve }, Ct);

        await res.ShouldBeErrorAsync(HttpStatusCode.BadRequest, "Du måste vara minst 13 år för att gå med");
        Assert.False(await factory.WithDb(db => db.PendingRegistrations.AnyAsync(p => p.Email == user.Email, Ct)));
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
        await first.RegisterAndVerifyAsync(factory, client);

        var res = await client.PostAsJsonAsync(
            "/auth/register",
            TestUser.New().RegisterRequest with { Username = first.Username.ToUpperInvariant() },
            Ct);

        await res.ShouldBeErrorAsync(HttpStatusCode.Conflict, UsernameTaken);
    }

    [Fact]
    public async Task Ny_registrering_på_en_obekräftad_adress_ersätter_den_förra()
    {
        var first = TestUser.New();
        var second = TestUser.New() with { Email = first.Email, Password = "ett-annat-lösenord" };
        var client = factory.CreateBrowser();
        await first.RegisterAsync(client);
        var link = await first.GetVerificationAsync(factory);
        await client.PostAsJsonAsync(
            "/auth/register",
            second.RegisterRequest with { FirstName = null, BirthDate = "2006-07-08", SexAssignedAtBirth = "tjej" },
            Ct);

        // Inget nytt mejl inom en minut, men den första länken gäller med det nya lösenordet.
        await (await VerifyAsync(client, link)).ShouldBeErrorAsync(HttpStatusCode.Unauthorized, WrongPassword);
        Assert.Equal(
            HttpStatusCode.NoContent,
            (await VerifyAsync(client, link with { Password = second.Password })).StatusCode);

        // Alla uppgifter är från den andra registreringen, inga från den första.
        var saved = await factory.WithDb(db => db.Users.SingleAsync(u => u.Email == first.Email, Ct));
        Assert.Equal(second.Username, saved.UserName);
        Assert.Null(saved.FirstName);
        Assert.Equal(new DateOnly(2006, 7, 8), saved.BirthDate);
        Assert.Equal("tjej", saved.SexAssignedAtBirth);
    }

    [Fact]
    public async Task Samtidiga_registreringar_med_samma_epost_ger_en_väntande_och_ett_mejl()
    {
        var email = TestUser.New().Email;

        var responses = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ =>
            factory.CreateBrowser().PostAsJsonAsync(
                "/auth/register", (TestUser.New() with { Email = email }).RegisterRequest, Ct)));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.NoContent, r.StatusCode));
        Assert.Equal(1, await factory.WithDb(db => db.PendingRegistrations.CountAsync(p => p.Email == email, Ct)));
        await factory.WaitForEarlierEmailsAsync();
        Assert.Single(factory.Emails.SentTo(email));
    }

    // --- Ingen ska kunna ta över eller upptäcka någon annans adress ---

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Den_som_registrerar_någon_annans_adress_får_aldrig_kontot(bool strangerFirst)
    {
        var owner = TestUser.New();
        var stranger = TestUser.New() with { Email = owner.Email, Password = "främlingens-lösenord" };
        var ownerBrowser = factory.CreateBrowser();
        var strangerBrowser = factory.CreateBrowser();

        if (strangerFirst)
        {
            await stranger.RegisterAsync(strangerBrowser);
        }
        await owner.RegisterAsync(ownerBrowser);
        if (!strangerFirst)
        {
            await stranger.RegisterAsync(strangerBrowser);
            // Ägarens lösenord stämmer inte längre. Då skapas inget konto, hellre än fel konto …
            await (await VerifyAsync(ownerBrowser, await owner.GetVerificationAsync(factory)))
                .ShouldBeErrorAsync(HttpStatusCode.Unauthorized, WrongPassword);
            Assert.False(await AccountExistsAsync(owner));
            // … och ägaren registrerar sig igen.
            await owner.RegisterAsync(ownerBrowser);
        }

        // Ägaren öppnar det första mejlet, oavsett vems registrering som utlöste det.
        var link = await owner.GetVerificationAsync(factory);
        Assert.Equal(HttpStatusCode.NoContent, (await VerifyAsync(ownerBrowser, link)).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await owner.LoginAsync(factory.CreateBrowser())).StatusCode);
        await (await stranger.LoginAsync(strangerBrowser))
            .ShouldBeErrorAsync(HttpStatusCode.Unauthorized, WrongCredentials);
        var saved = await factory.WithDb(db => db.Users.SingleAsync(u => u.Email == owner.Email, Ct));
        Assert.Equal(owner.Username, saved.UserName);
    }

    [Fact]
    public async Task Registrering_på_en_upptagen_adress_rör_inte_kontot_och_mejlar_ägaren_högst_en_gång_per_dygn()
    {
        var owner = TestUser.New();
        await owner.RegisterAndVerifyAsync(factory, factory.CreateBrowser());
        var before = await factory.WithDb(db => db.Users.SingleAsync(u => u.Email == owner.Email, Ct));
        var stranger = TestUser.New() with { Email = owner.Email.ToUpperInvariant(), Password = "främlingens-lösenord" };
        var client = factory.CreateBrowser();

        await stranger.RegisterAsync(client);
        await stranger.RegisterAsync(client);
        await factory.WaitForEarlierEmailsAsync();

        // Nummer ett är bekräftelsemejlet från ägarens egen registrering.
        var mail = Assert.Single(factory.Emails.SentTo(owner.Email).Skip(1));
        Assert.Equal("Du har redan ett konto — Näthänget", mail.Subject);
        Assert.Contains("https://nathanget.test/login", mail.Text);
        var after = await factory.WithDb(db => db.Users.SingleAsync(u => u.Email == owner.Email, Ct));
        Assert.Equal(before.UserName, after.UserName);
        Assert.Equal(before.PasswordHash, after.PasswordHash);
        Assert.Equal(before.SecurityStamp, after.SecurityStamp);
        // Främlingens uppgifter sparas inte.
        Assert.False(await factory.WithDb(db => db.PendingRegistrations.AnyAsync(p => p.Email == owner.Email, Ct)));
    }

    [Fact]
    public async Task Två_anrop_i_rad_avslöjar_inte_vem_som_har_konto()
    {
        var member = TestUser.New();
        await member.RegisterAndVerifyAsync(factory, factory.CreateBrowser());
        var known = TestUser.New() with { Email = member.Email, Password = "främlingens-lösenord" };
        var unknown = TestUser.New();

        foreach (var attempt in new[] { known, unknown })
        {
            var client = factory.CreateBrowser();
            await attempt.RegisterAsync(client);

            // Registrera och försök logga in.
            foreach (var identifier in new[] { attempt.Email, attempt.Username })
            {
                await (await attempt.LoginAsync(client, identifier))
                    .ShouldBeErrorAsync(HttpStatusCode.Unauthorized, WrongCredentials);
            }
            // Registrera och se om smeknamnet blev upptaget.
            await (attempt with { Email = TestUser.New().Email }).RegisterAsync(client);
        }
    }

    [Fact]
    public async Task Servern_gör_samma_databasanrop_oavsett_om_adressen_har_ett_konto()
    {
        // Svarstiden går inte att testa stabilt, men det som styr den går att jämföra.
        var member = TestUser.New();
        await member.RegisterAndVerifyAsync(factory, factory.CreateBrowser());

        async Task<IReadOnlyList<string>> SqlAsync(string email, Func<HttpClient, string, Task> call)
        {
            var client = factory.CreateBrowser();
            await call(client, email);
            return factory.SqlFor(client);
        }

        async Task SameSqlAsync(int count, Func<HttpClient, string, Task> call)
        {
            var known = await SqlAsync(member.Email, call);
            Assert.Equal(count, known.Count);
            Assert.Equal(known, await SqlAsync(TestUser.New().Email, call));
        }

        await SameSqlAsync(2, (client, email) => (TestUser.New() with { Email = email }).RegisterAsync(client));
        await SameSqlAsync(0, Resend);
        await SameSqlAsync(2, (client, email) => member.LoginAsync(client, email, "fel-lösenord"));
    }

    [Fact]
    public async Task Mejlen_innehåller_inget_som_den_som_registrerade_sig_skrev()
    {
        var user = TestUser.New();
        var client = factory.CreateBrowser();
        await client.PostAsJsonAsync(
            "/auth/register", user.RegisterRequest with { FirstName = "Ring-mig-nu" }, Ct);
        await user.GetVerificationAsync(factory);

        var mail = Assert.Single(factory.Emails.SentTo(user.Email));
        foreach (var text in new[] { mail.Subject, mail.Text, mail.Html })
        {
            Assert.DoesNotContain(user.Username, text);
            Assert.DoesNotContain("Ring-mig-nu", text);
        }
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
    public async Task Länk_och_lösenord_loggar_in_men_länken_fungerar_bara_en_gång()
    {
        var user = TestUser.New();
        var client = factory.CreateBrowser();
        await user.RegisterAsync(client);
        var verification = await user.GetVerificationAsync(factory);

        Assert.Equal(HttpStatusCode.NoContent, (await VerifyAsync(client, verification)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/auth/session", Ct)).StatusCode);

        var other = factory.CreateBrowser();
        await (await VerifyAsync(other, verification)).ShouldBeErrorAsync(HttpStatusCode.NotFound, InvalidLink);
        Assert.Equal(HttpStatusCode.Unauthorized, (await other.GetAsync("/auth/session", Ct)).StatusCode);
    }

    [Fact]
    public async Task Länken_räcker_inte_utan_rätt_lösenord()
    {
        var user = TestUser.New();
        var client = factory.CreateBrowser();
        await user.RegisterAsync(client);
        var verification = await user.GetVerificationAsync(factory);

        foreach (var password in new[] { "", "fel-lösenord", user.Password.ToUpperInvariant() })
        {
            var res = await VerifyAsync(client, verification with { Password = password });
            await res.ShouldBeErrorAsync(HttpStatusCode.Unauthorized, WrongPassword);
            Assert.False(res.Headers.Contains("Set-Cookie"));
        }
        Assert.False(await AccountExistsAsync(user));

        // Ett felskrivet lösenord förstör inte länken.
        Assert.Equal(HttpStatusCode.NoContent, (await VerifyAsync(client, verification)).StatusCode);
    }

    [Fact]
    public async Task Samtidiga_bekräftelser_ger_ett_konto()
    {
        var user = TestUser.New();
        await user.RegisterAsync(factory.CreateBrowser());
        var verification = await user.GetVerificationAsync(factory);

        var responses = await Task.WhenAll(
            Enumerable.Range(0, 5).Select(_ => VerifyAsync(factory.CreateBrowser(), verification)));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.NoContent);
        Assert.Equal(4, responses.Count(r => r.StatusCode == HttpStatusCode.NotFound));
        Assert.Equal(1, await factory.WithDb(db => db.Users.CountAsync(u => u.Email == user.Email, Ct)));
    }

    [Fact]
    public async Task Den_som_bekräftar_först_får_smeknamnet_och_den_andra_väljer_ett_nytt()
    {
        var fast = TestUser.New();
        var slow = TestUser.New() with { Username = fast.Username.ToLowerInvariant() };
        var client = factory.CreateBrowser();
        await slow.RegisterAsync(client);
        await fast.RegisterAndVerifyAsync(factory, factory.CreateBrowser());
        var link = await slow.GetVerificationAsync(factory);

        await (await VerifyAsync(client, link)).ShouldBeErrorAsync(HttpStatusCode.Conflict, UsernameTaken);
        // Samma regler för det nya smeknamnet som vid registreringen.
        await (await VerifyAsync(client, link with { Username = "k" }))
            .ShouldBeErrorAsync(HttpStatusCode.BadRequest, "Smeknamnet måste vara minst 2 tecken");
        await (await VerifyAsync(client, link with { Username = "Admin_1" }))
            .ShouldBeErrorAsync(HttpStatusCode.BadRequest, "Smeknamnet går inte att använda. Välj ett annat.");
        Assert.False(await AccountExistsAsync(slow));

        var replacement = TestUser.New().Username;
        Assert.Equal(
            HttpStatusCode.NoContent,
            (await VerifyAsync(client, link with { Username = $" {replacement} " })).StatusCode);
        var session = await client.GetFromJsonAsync<SessionResponse>("/auth/session", Ct);
        Assert.Equal(replacement, session?.DisplayUsername);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("%%%")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public async Task Trasig_länk_ger_404(string token)
    {
        var res = await VerifyAsync(factory.CreateBrowser(), new VerifyEmailRequest(token, "hemligt123"));

        await res.ShouldBeErrorAsync(HttpStatusCode.NotFound, InvalidLink);
    }

    [Fact]
    public async Task Obekräftade_registreringar_gäller_i_7_dagar_och_raderas_sedan()
    {
        var old = TestUser.New();
        var fresh = TestUser.New();
        var member = TestUser.New();
        var client = factory.CreateBrowser();
        await old.RegisterAsync(client);
        await fresh.RegisterAsync(client);
        await member.RegisterAndVerifyAsync(factory, factory.CreateBrowser());
        var oldLink = await old.GetVerificationAsync(factory);
        var now = DateTimeOffset.UtcNow;
        await SetAgeAsync(old, now.AddDays(-7));
        await SetAgeAsync(fresh, now.AddDays(-7).AddMinutes(5));
        await factory.WithDb(db => db.Users
            .Where(u => u.Email == member.Email)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.CreatedAt, now.AddDays(-30)), Ct));

        // Länken slutar gälla direkt, även om städningen inte har hunnit köra.
        await (await VerifyAsync(client, oldLink)).ShouldBeErrorAsync(HttpStatusCode.NotFound, InvalidLink);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<PendingRegistrationCleanup>().DeleteExpiredAsync(Ct);
        }

        Assert.False(await factory.WithDb(db => db.PendingRegistrations.AnyAsync(p => p.Email == old.Email, Ct)));
        Assert.True(await factory.WithDb(db => db.PendingRegistrations.AnyAsync(p => p.Email == fresh.Email, Ct)));
        Assert.True(await AccountExistsAsync(member));
    }

    private Task SetAgeAsync(TestUser user, DateTimeOffset createdAt) => factory.WithDb(db => db.PendingRegistrations
        .Where(p => p.Email == user.Email)
        .ExecuteUpdateAsync(s => s.SetProperty(p => p.CreatedAt, createdAt), Ct));

    [Fact]
    public async Task Ny_länk_har_en_spärrtid_och_okänd_adress_får_inget_mejl()
    {
        var user = TestUser.New();
        var unknown = TestUser.New();
        var client = factory.CreateBrowser();
        await user.RegisterAsync(client);

        Assert.Equal(HttpStatusCode.NoContent, (await Resend(client, unknown.Email)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Resend(client, user.Email)).StatusCode);
        await factory.WaitForEarlierEmailsAsync();
        Assert.Empty(factory.Emails.SentTo(unknown.Email));
        Assert.Single(factory.Emails.SentTo(user.Email));

        // När spärrtiden har gått skickas ett nytt, och den länken fungerar.
        await factory.WithDb(db => db.PendingRegistrations
            .Where(p => p.Email == user.Email)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.EmailSentAt, DateTimeOffset.UtcNow.AddMinutes(-2)), Ct));
        Assert.Equal(HttpStatusCode.NoContent, (await Resend(client, user.Email)).StatusCode);
        var link = await user.GetVerificationAsync(factory, number: 2);
        Assert.Equal(HttpStatusCode.NoContent, (await VerifyAsync(client, link)).StatusCode);
    }

    private Task<bool> AccountExistsAsync(TestUser user) =>
        factory.WithDb(db => db.Users.AnyAsync(u => u.Email == user.Email, Ct));

    private static Task<HttpResponseMessage> VerifyAsync(HttpClient client, VerifyEmailRequest request) =>
        client.PostAsJsonAsync("/auth/verify-email", request, Ct);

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

        for (var i = 0; i < 9; i++)
        {
            await user.LoginAsync(attacker, password: "fel-lösenord");
        }
        // Nio räcker inte, och en lyckad inloggning nollställer räkningen.
        Assert.Equal(HttpStatusCode.OK, (await user.LoginAsync(factory.CreateBrowser())).StatusCode);

        // Samtidiga försök räknas alla.
        await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => user.LoginAsync(attacker, password: "fel-lösenord")));

        await (await user.LoginAsync(factory.CreateBrowser()))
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
