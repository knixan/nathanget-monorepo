using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.WebUtilities;
using Nathanget.Api.Features.Auth;
using Nathanget.Api.Http;

namespace Nathanget.Tests;

/// <summary>En unik användare per test, och stegen från registrering till inloggad.</summary>
public sealed partial record TestUser(string Username, string Email, string Password = "hemligt123")
{
    public static TestUser New()
    {
        var id = Guid.NewGuid().ToString("N")[..12];
        return new TestUser($"Kalle_{id}", $"kalle.{id}@example.com");
    }

    public RegisterRequest RegisterRequest => new(
        Username,
        Email,
        Password,
        BirthDate: "2005-03-04",
        SexAssignedAtBirth: "kille",
        AcceptTerms: true,
        FirstName: "Kalle");

    public async Task RegisterAsync(HttpClient client)
    {
        var res = await client.PostAsJsonAsync("/auth/register", RegisterRequest, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NoContent, res.StatusCode);
    }

    /// <summary>Länken från mejlet, tillsammans med användarens eget lösenord.</summary>
    public async Task<VerifyEmailRequest> GetVerificationAsync(DatabaseApiFactory factory, int number = 1)
    {
        var mail = await factory.Emails.WaitForAsync(Email, number);
        var url = new Uri(UrlPattern().Match(mail.Text).Value);
        Assert.Equal("https://nathanget.test/verify-email", url.GetLeftPart(UriPartial.Path));
        var query = QueryHelpers.ParseQuery(url.Query);
        return new VerifyEmailRequest(query["token"].ToString(), Password);
    }

    /// <summary>Registrerar och verifierar. <paramref name="client"/> är inloggad efteråt.</summary>
    public async Task RegisterAndVerifyAsync(DatabaseApiFactory factory, HttpClient client)
    {
        await RegisterAsync(client);
        var verification = await GetVerificationAsync(factory);
        var res = await client.PostAsJsonAsync("/auth/verify-email", verification, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NoContent, res.StatusCode);
    }

    public Task<HttpResponseMessage> LoginAsync(HttpClient client, string? identifier = null, string? password = null) =>
        client.PostAsJsonAsync(
            "/auth/login",
            new LoginRequest(identifier ?? Email, password ?? Password),
            TestContext.Current.CancellationToken);

    [GeneratedRegex(@"https://\S+")]
    private static partial Regex UrlPattern();
}

public static class HttpResponseExtensions
{
    public static async Task ShouldBeErrorAsync(this HttpResponseMessage res, HttpStatusCode status, string message)
    {
        Assert.Equal(status, res.StatusCode);
        var body = await res.Content.ReadFromJsonAsync<ErrorResponse>(TestContext.Current.CancellationToken);
        Assert.Equal(message, body?.Error);
    }
}
