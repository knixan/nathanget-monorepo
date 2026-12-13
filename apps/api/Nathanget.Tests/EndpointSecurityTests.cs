using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Nathanget.Tests;

/// <summary>
/// Fångar en ny endpoint där någon glömt skyddet. Öppna endpoints måste säga det
/// uttryckligen med AllowAnonymous().
/// </summary>
public class EndpointSecurityTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private List<RouteEndpoint> Endpoints =>
        [.. factory.Services.GetServices<EndpointDataSource>().SelectMany(s => s.Endpoints).OfType<RouteEndpoint>()];

    [Fact]
    public void Alla_endpoints_kräver_inloggning_eller_är_uttryckligen_öppna()
    {
        Assert.NotEmpty(Endpoints);
        Assert.All(Endpoints, e => Assert.True(
            e.Metadata.GetMetadata<IAuthorizeData>() is not null
                || e.Metadata.GetMetadata<IAllowAnonymous>() is not null,
            $"{e.DisplayName} saknar RequireAuthorization() eller AllowAnonymous()"));
    }

    [Fact]
    public void Alla_endpoints_utom_health_har_rate_limiting()
    {
        Assert.All(Endpoints.Where(e => e.RoutePattern.RawText != "/health"), e => Assert.True(
            e.Metadata.GetMetadata<EnableRateLimitingAttribute>() is not null,
            $"{e.DisplayName} saknar RequireRateLimiting()"));
    }
}
