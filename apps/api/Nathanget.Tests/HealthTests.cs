using System.Net;
using System.Net.Http.Json;
using Nathanget.Api.Http;

namespace Nathanget.Tests;

public class HealthTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Svarar_503_med_felmeddelande_när_databasen_inte_går_att_nå()
    {
        var client = factory.CreateClient();

        var res = await client.GetAsync("/health", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, res.StatusCode);
        var body = await res.Content.ReadFromJsonAsync<ErrorResponse>(TestContext.Current.CancellationToken);
        Assert.Equal("Databasen svarar inte", body?.Error);
    }

    [Fact]
    public async Task Felsvaret_avslöjar_inget_om_databasen()
    {
        var client = factory.CreateClient();

        var res = await client.GetAsync("/health", TestContext.Current.CancellationToken);
        var text = await res.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.DoesNotContain("127.0.0.1", text);
        Assert.DoesNotContain("Npgsql", text);
        Assert.DoesNotContain("finns_inte", text);
    }

    [Fact]
    public async Task Har_säkerhetsheaders()
    {
        var client = factory.CreateClient();

        var res = await client.GetAsync("/health", TestContext.Current.CancellationToken);

        Assert.Equal("nosniff", res.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", res.Headers.GetValues("X-Frame-Options").Single());
        Assert.Contains("default-src 'none'", res.Headers.GetValues("Content-Security-Policy").Single());
    }
}
