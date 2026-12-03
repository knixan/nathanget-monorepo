using System.Net;

namespace Nathanget.Tests;

public class OpenApiTests
{
    [Fact]
    public async Task OpenApi_dokumentet_finns_i_Development()
    {
        await using var factory = new DevelopmentApiFactory();
        var client = factory.CreateClient();

        var res = await client.GetAsync("/openapi/v1.json", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var json = await res.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Contains("/health", json);
    }

    [Fact]
    public async Task OpenApi_dokumentet_och_Scalar_är_avstängda_i_produktion()
    {
        await using var factory = new ApiFactory();
        var client = factory.CreateClient();

        var openApi = await client.GetAsync("/openapi/v1.json", TestContext.Current.CancellationToken);
        var scalar = await client.GetAsync("/scalar", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, openApi.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, scalar.StatusCode);
    }
}
