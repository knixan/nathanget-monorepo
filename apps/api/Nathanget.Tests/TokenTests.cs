using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.EntityFrameworkCore;
using Nathanget.Api.Features.Auth;

namespace Nathanget.Tests;

/// <summary>Inloggning med token (mobilen). Samma regler som med cookie.</summary>
[Collection(DatabaseCollection.Name)]
public class TokenTests(DatabaseApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static Task<HttpResponseMessage> TokenAsync(HttpClient client, string identifier, string password) =>
        client.PostAsJsonAsync("/auth/token", new LoginRequest(identifier, password), Ct);

    private static Task<HttpResponseMessage> RefreshAsync(HttpClient client, string refreshToken) =>
        client.PostAsJsonAsync("/auth/token/refresh", new RefreshTokenRequest(refreshToken), Ct);

    private static async Task<HttpResponseMessage> SessionAsync(HttpClient client, string accessToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/auth/session");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return await client.SendAsync(request, Ct);
    }

    private async Task<(TestUser User, HttpClient Phone, AccessTokenResponse Tokens)> InloggadAsync()
    {
        var user = TestUser.New();
        await user.RegisterAndVerifyAsync(factory, factory.CreateBrowser());
        // En ny klient utan cookie från verifieringen.
        var phone = factory.CreateBrowser();
        var res = await TokenAsync(phone, user.Username, user.Password);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.False(res.Headers.Contains("Set-Cookie"));
        return (user, phone, (await res.Content.ReadFromJsonAsync<AccessTokenResponse>(Ct))!);
    }

    [Fact]
    public async Task Access_token_ger_tillgång_till_samma_endpoints()
    {
        var (user, phone, tokens) = await InloggadAsync();

        var res = await SessionAsync(phone, tokens.AccessToken);

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var session = await res.Content.ReadFromJsonAsync<SessionResponse>(Ct);
        Assert.Equal(user.Username, session?.DisplayUsername);
        Assert.Equal(15 * 60, tokens.ExpiresIn);
        // Ryms i iOS Keychain även på äldre versioner (ca 2 kB per värde).
        Assert.InRange(tokens.RefreshToken.Length, 1, 2000);
    }

    [Theory]
    [InlineData("påhittat")]
    [InlineData("")]
    public async Task Ogiltigt_token_ger_401_med_felmeddelande(string token)
    {
        var client = factory.CreateBrowser();
        var request = new HttpRequestMessage(HttpMethod.Get, "/me/profile");
        request.Headers.TryAddWithoutValidation("Authorization", $"Bearer {Uri.EscapeDataString(token)}");

        await (await client.SendAsync(request, Ct)).ShouldBeErrorAsync(HttpStatusCode.Unauthorized, "Inte inloggad");
        await (await RefreshAsync(client, token)).ShouldBeErrorAsync(HttpStatusCode.Unauthorized, "Inte inloggad");
    }

    [Fact]
    public async Task Refresh_ger_nya_tokens_och_de_två_sorterna_går_inte_att_blanda_ihop()
    {
        var (_, phone, tokens) = await InloggadAsync();

        var res = await RefreshAsync(phone, tokens.RefreshToken);

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var renewed = (await res.Content.ReadFromJsonAsync<AccessTokenResponse>(Ct))!;
        Assert.Equal(HttpStatusCode.OK, (await SessionAsync(phone, renewed.AccessToken)).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await SessionAsync(phone, tokens.RefreshToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(phone, tokens.AccessToken)).StatusCode);
    }

    [Fact]
    public async Task Refresh_nekas_när_kontots_SecurityStamp_har_ändrats_eller_kontot_är_borta()
    {
        var (changed, phone, tokens) = await InloggadAsync();
        await factory.WithDb(db => db.Users
            .Where(u => u.Email == changed.Email)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.SecurityStamp, "ny"), Ct));
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(phone, tokens.RefreshToken)).StatusCode);

        var (deleted, otherPhone, otherTokens) = await InloggadAsync();
        await factory.WithDb(db => db.Users.Where(u => u.Email == deleted.Email).ExecuteDeleteAsync(Ct));
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(otherPhone, otherTokens.RefreshToken)).StatusCode);
    }

    [Fact]
    public async Task Token_kräver_verifierad_epost_och_rätt_lösenord()
    {
        var user = TestUser.New();
        var client = factory.CreateBrowser();
        await user.RegisterAsync(client);

        await (await TokenAsync(client, user.Email, "fel-lösenord")).ShouldBeErrorAsync(
            HttpStatusCode.Unauthorized, "Fel uppgifter. Kontrollera e-post/smeknamn och lösenord.");
        await (await TokenAsync(client, user.Email, user.Password)).ShouldBeErrorAsync(
            HttpStatusCode.Forbidden, "Din e-post är inte bekräftad än");
    }

    [Fact]
    public async Task Okänd_adress_ger_404_med_felmeddelande() =>
        await (await factory.CreateBrowser().GetAsync("/finns-inte", Ct))
            .ShouldBeErrorAsync(HttpStatusCode.NotFound, "Finns inte");
}
