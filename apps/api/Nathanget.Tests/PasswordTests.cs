using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nathanget.Api.Features.Auth;

namespace Nathanget.Tests;

/// <summary>Glömt lösenord (länk via mejl) och byta lösenord i Inställningar.</summary>
[Collection(DatabaseCollection.Name)]
public partial class PasswordTests(DatabaseApiFactory factory)
{
    private const string InvalidLink = "Länken är ogiltig eller har gått ut.";
    private const string WrongCredentials = "Fel uppgifter. Kontrollera e-post/smeknamn och lösenord.";
    private const string NewPassword = "nytt-hemligt-456";
    private const string ResetSubject = "Välj ett nytt lösenord — Näthänget";
    private const string ChangedSubject = "Ditt lösenord har ändrats — Näthänget";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // --- Glömt lösenord ---

    [Fact]
    public async Task Glömt_lösenord_svarar_likadant_utan_databasanrop_och_mejlar_bara_konton()
    {
        var member = TestUser.New();
        await member.RegisterAndVerifyAsync(factory, factory.CreateBrowser());
        var pending = TestUser.New();
        await pending.RegisterAsync(factory.CreateBrowser());
        await pending.GetVerificationAsync(factory);
        var unknown = TestUser.New();

        foreach (var email in new[] { member.Email, pending.Email, unknown.Email })
        {
            var client = factory.CreateBrowser();
            Assert.Equal(HttpStatusCode.NoContent, (await ForgotAsync(client, email)).StatusCode);
            // Svarstiden går inte att testa stabilt, men det som styr den går att jämföra.
            Assert.Empty(factory.SqlFor(client));
        }

        await factory.WaitForEarlierEmailsAsync();
        Assert.Single(factory.Emails.SentTo(member.Email), m => m.Subject == ResetSubject);
        Assert.DoesNotContain(factory.Emails.SentTo(pending.Email), m => m.Subject == ResetSubject);
        Assert.Empty(factory.Emails.SentTo(unknown.Email));
    }

    [Fact]
    public async Task Ogiltig_adress_ger_400()
    {
        var res = await ForgotAsync(factory.CreateBrowser(), "inte-en-adress");

        await res.ShouldBeErrorAsync(HttpStatusCode.BadRequest, "Ogiltig e-postadress");
    }

    [Fact]
    public async Task Mejlet_påminner_om_smeknamnet_och_säger_hur_länge_länken_gäller()
    {
        var user = TestUser.New();
        await user.RegisterAndVerifyAsync(factory, factory.CreateBrowser());

        await ForgotAsync(factory.CreateBrowser(), user.Email);
        var mail = await WaitForMailAsync(user, ResetSubject);

        Assert.Contains(user.Username, mail.Text);
        Assert.Contains($"<strong>{user.Username}</strong>", mail.Html);
        Assert.Contains("60 minuter", mail.Text);
    }

    [Fact]
    public async Task Länken_ger_ett_nytt_lösenord_en_gång_och_loggar_ut_alla_andra()
    {
        var (user, phone, tokens) = await LoggedInOnPhoneAsync();
        var token = await RequestResetAsync(user);
        var client = factory.CreateBrowser();

        Assert.Equal(HttpStatusCode.NoContent, (await ResetAsync(client, token, NewPassword)).StatusCode);
        await (await ResetAsync(client, token, "ett-tredje-lösenord")).ShouldBeErrorAsync(HttpStatusCode.NotFound, InvalidLink);

        await (await user.LoginAsync(factory.CreateBrowser())).ShouldBeErrorAsync(HttpStatusCode.Unauthorized, WrongCredentials);
        Assert.Equal(HttpStatusCode.OK, (await user.LoginAsync(factory.CreateBrowser(), password: NewPassword)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(phone, tokens.RefreshToken)).StatusCode);
        await WaitForMailAsync(user, ChangedSubject);
    }

    [Fact]
    public async Task En_ny_länk_gör_inte_den_förra_ogiltig_men_ett_nytt_lösenord_gör_alla_ogiltiga()
    {
        var user = TestUser.New();
        await user.RegisterAndVerifyAsync(factory, factory.CreateBrowser());
        var first = await RequestResetAsync(user);
        await AllowNewResetMailAsync(user);
        var second = await RequestResetAsync(user, number: 2);
        var client = factory.CreateBrowser();

        Assert.Equal(HttpStatusCode.NoContent, (await ResetAsync(client, first, NewPassword)).StatusCode);

        await (await ResetAsync(client, second, "ett-tredje-lösenord")).ShouldBeErrorAsync(HttpStatusCode.NotFound, InvalidLink);
    }

    [Fact]
    public async Task Mejlet_har_en_spärrtid_på_5_minuter()
    {
        var user = TestUser.New();
        await user.RegisterAndVerifyAsync(factory, factory.CreateBrowser());
        var client = factory.CreateBrowser();

        await ForgotAsync(client, user.Email);
        await ForgotAsync(client, user.Email);
        await factory.WaitForEarlierEmailsAsync();
        Assert.Single(factory.Emails.SentTo(user.Email), m => m.Subject == ResetSubject);

        // När spärrtiden har gått skickas ett nytt.
        await AllowNewResetMailAsync(user);
        await ForgotAsync(client, user.Email);
        await WaitForMailAsync(user, ResetSubject, number: 2);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("%%%")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public async Task Trasig_länk_ger_404(string token)
    {
        var res = await ResetAsync(factory.CreateBrowser(), token, NewPassword);

        await res.ShouldBeErrorAsync(HttpStatusCode.NotFound, InvalidLink);
    }

    [Fact]
    public async Task Länken_från_bekräftelsemejlet_går_inte_att_använda()
    {
        var user = TestUser.New();
        await user.RegisterAsync(factory.CreateBrowser());
        var verification = await user.GetVerificationAsync(factory);

        var res = await ResetAsync(factory.CreateBrowser(), verification.Token, NewPassword);

        await res.ShouldBeErrorAsync(HttpStatusCode.NotFound, InvalidLink);
    }

    [Fact]
    public async Task Utgången_länk_ger_404()
    {
        await using var expired = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
            s.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.Zero)));
        var client = DatabaseApiFactory.CreateBrowser(expired);
        var user = TestUser.New();
        await user.RegisterAndVerifyAsync(factory, client);

        // Länken måste skapas av samma server, annars kan den inte läsas alls.
        await ForgotAsync(client, user.Email);
        var token = ResetToken(await WaitForMailAsync(user, ResetSubject));

        await (await ResetAsync(client, token, NewPassword)).ShouldBeErrorAsync(HttpStatusCode.NotFound, InvalidLink);
    }

    [Fact]
    public async Task För_kort_lösenord_ger_400_och_länken_gäller_fortfarande()
    {
        var user = TestUser.New();
        await user.RegisterAndVerifyAsync(factory, factory.CreateBrowser());
        var token = await RequestResetAsync(user);
        var client = factory.CreateBrowser();

        await (await ResetAsync(client, token, "kort")).ShouldBeErrorAsync(
            HttpStatusCode.BadRequest, "Lösenordet måste vara minst 8 tecken");

        Assert.Equal(HttpStatusCode.NoContent, (await ResetAsync(client, token, NewPassword)).StatusCode);
    }

    [Fact]
    public async Task Ett_nytt_lösenord_tar_bort_spärren_efter_felaktiga_inloggningar()
    {
        var user = TestUser.New();
        await user.RegisterAndVerifyAsync(factory, factory.CreateBrowser());
        await factory.WithDb(db => db.Users
            .Where(u => u.Email == user.Email)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.LockoutEnd, DateTimeOffset.UtcNow.AddMinutes(5)), Ct));
        var token = await RequestResetAsync(user);

        Assert.Equal(HttpStatusCode.NoContent, (await ResetAsync(factory.CreateBrowser(), token, NewPassword)).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await user.LoginAsync(factory.CreateBrowser(), password: NewPassword)).StatusCode);
    }

    // --- Byta lösenord ---

    [Fact]
    public async Task Utloggad_kan_inte_byta_lösenord()
    {
        var res = await ChangeAsync(factory.CreateBrowser(), "hemligt123", NewPassword);

        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Byte_kräver_rätt_nuvarande_lösenord_och_felen_räknas_mot_spärren()
    {
        var user = TestUser.New();
        var client = factory.CreateBrowser();
        await user.RegisterAndVerifyAsync(factory, client);

        await (await ChangeAsync(client, "fel-lösenord", NewPassword)).ShouldBeErrorAsync(
            HttpStatusCode.Unauthorized, "Fel lösenord. Skriv lösenordet du loggar in med nu.");
        await (await ChangeAsync(client, "", NewPassword)).ShouldBeErrorAsync(
            HttpStatusCode.BadRequest, "Ange ditt nuvarande lösenord");
        await (await ChangeAsync(client, user.Password, "kort")).ShouldBeErrorAsync(
            HttpStatusCode.BadRequest, "Lösenordet måste vara minst 8 tecken");
        // Fel nuvarande lösenord räknas också när det nya är ogiltigt.
        await (await ChangeAsync(client, "fel-igen", "kort")).ShouldBeErrorAsync(
            HttpStatusCode.Unauthorized, "Fel lösenord. Skriv lösenordet du loggar in med nu.");

        Assert.Equal(2, await factory.WithDb(db => db.Users
            .Where(u => u.Email == user.Email).Select(u => u.AccessFailedCount).SingleAsync(Ct)));
        Assert.Equal(HttpStatusCode.OK, (await user.LoginAsync(factory.CreateBrowser())).StatusCode);
    }

    [Fact]
    public async Task Samtidiga_byten_ger_ett_byte_och_inget_500()
    {
        var user = TestUser.New();
        var client = factory.CreateBrowser();
        await user.RegisterAndVerifyAsync(factory, client);

        var responses = await Task.WhenAll(Enumerable.Range(1, 3).Select(n =>
            ChangeAsync(client, user.Password, $"samtidigt-{n}-abc")));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.NoContent);
        Assert.All(responses.Where(r => r.StatusCode != HttpStatusCode.NoContent), r =>
            Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode));
    }

    [Fact]
    public async Task Spärrat_konto_kan_inte_byta_lösenord()
    {
        var user = TestUser.New();
        var client = factory.CreateBrowser();
        await user.RegisterAndVerifyAsync(factory, client);
        await factory.WithDb(db => db.Users
            .Where(u => u.Email == user.Email)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.LockoutEnd, DateTimeOffset.UtcNow.AddMinutes(5)), Ct));

        await (await ChangeAsync(client, user.Password, NewPassword)).ShouldBeErrorAsync(
            HttpStatusCode.Unauthorized, "För många felaktiga försök. Vänta några minuter och försök igen.");
    }

    [Fact]
    public async Task Byte_loggar_ut_alla_andra_men_inte_den_som_bytte()
    {
        // Kontrollerar SecurityStamp vid varje anrop i stället för var 5:e minut.
        await using var app = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
            s.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.Zero)));
        var user = TestUser.New();
        var laptop = DatabaseApiFactory.CreateBrowser(app);
        await user.RegisterAndVerifyAsync(factory, laptop);
        var other = DatabaseApiFactory.CreateBrowser(app);
        Assert.Equal(HttpStatusCode.OK, (await user.LoginAsync(other)).StatusCode);
        var phone = DatabaseApiFactory.CreateBrowser(app);
        var tokens = await TokenAsync(phone, user);

        Assert.Equal(HttpStatusCode.NoContent, (await ChangeAsync(laptop, user.Password, NewPassword)).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await laptop.GetAsync("/auth/session", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await other.GetAsync("/auth/session", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(phone, tokens.RefreshToken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await user.LoginAsync(DatabaseApiFactory.CreateBrowser(app), password: NewPassword)).StatusCode);
        await WaitForMailAsync(user, ChangedSubject);
    }

    [Fact]
    public async Task Byte_med_token_fungerar_och_gamla_refresh_token_slutar_gälla()
    {
        var (user, phone, tokens) = await LoggedInOnPhoneAsync();
        var request = new HttpRequestMessage(HttpMethod.Post, "/auth/change-password")
        {
            Content = JsonContent.Create(new ChangePasswordRequest(user.Password, NewPassword)),
        };
        request.Headers.Authorization = new("Bearer", tokens.AccessToken);

        var res = await phone.SendAsync(request, Ct);

        Assert.Equal(HttpStatusCode.NoContent, res.StatusCode);
        Assert.False(res.Headers.Contains("Set-Cookie"));
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(phone, tokens.RefreshToken)).StatusCode);
        await TokenAsync(phone, user with { Password = NewPassword });
    }

    // --- Hjälpmetoder ---

    private static Task<HttpResponseMessage> ForgotAsync(HttpClient client, string email) =>
        client.PostAsJsonAsync("/auth/forgot-password", new ForgotPasswordRequest(email), Ct);

    private static Task<HttpResponseMessage> ResetAsync(HttpClient client, string token, string password) =>
        client.PostAsJsonAsync("/auth/reset-password", new ResetPasswordRequest(token, password), Ct);

    private static Task<HttpResponseMessage> ChangeAsync(HttpClient client, string current, string next) =>
        client.PostAsJsonAsync("/auth/change-password", new ChangePasswordRequest(current, next), Ct);

    private static Task<HttpResponseMessage> RefreshAsync(HttpClient client, string refreshToken) =>
        client.PostAsJsonAsync("/auth/token/refresh", new RefreshTokenRequest(refreshToken), Ct);

    private static async Task<AccessTokenResponse> TokenAsync(HttpClient client, TestUser user)
    {
        var res = await client.PostAsJsonAsync("/auth/token", new LoginRequest(user.Username, user.Password), Ct);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        return (await res.Content.ReadFromJsonAsync<AccessTokenResponse>(Ct))!;
    }

    private async Task<(TestUser User, HttpClient Phone, AccessTokenResponse Tokens)> LoggedInOnPhoneAsync()
    {
        var user = TestUser.New();
        await user.RegisterAndVerifyAsync(factory, factory.CreateBrowser());
        var phone = factory.CreateBrowser();
        return (user, phone, await TokenAsync(phone, user));
    }

    /// <summary>Ber om en länk och returnerar token ur mejlet.</summary>
    private async Task<string> RequestResetAsync(TestUser user, int number = 1)
    {
        Assert.Equal(HttpStatusCode.NoContent, (await ForgotAsync(factory.CreateBrowser(), user.Email)).StatusCode);
        return ResetToken(await WaitForMailAsync(user, ResetSubject, number));
    }

    private Task AllowNewResetMailAsync(TestUser user) => factory.WithDb(db => db.Users
        .Where(u => u.Email == user.Email)
        .ExecuteUpdateAsync(s => s.SetProperty(u => u.PasswordResetEmailSentAt, DateTimeOffset.UtcNow.AddMinutes(-6)), Ct));

    private async Task<Api.Features.Email.EmailMessage> WaitForMailAsync(TestUser user, string subject, int number = 1)
    {
        for (var i = 0; i < 250; i++)
        {
            var mails = factory.Emails.SentTo(user.Email).Where(m => m.Subject == subject).ToList();
            if (mails.Count >= number)
            {
                return mails[number - 1];
            }
            await Task.Delay(20, Ct);
        }
        throw new TimeoutException($"Mejl nummer {number} \"{subject}\" kom aldrig.");
    }

    private static string ResetToken(Api.Features.Email.EmailMessage mail)
    {
        var url = new Uri(UrlPattern().Match(mail.Text).Value);
        Assert.Equal("https://nathanget.test/reset-password", url.GetLeftPart(UriPartial.Path));
        return QueryHelpers.ParseQuery(url.Query)["token"].ToString();
    }

    [GeneratedRegex(@"https://\S+")]
    private static partial Regex UrlPattern();
}
