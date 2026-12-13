using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Options;

namespace Nathanget.Tests;

public class ConfigurationTests
{
    [Theory]
    [InlineData("ConnectionStrings:Default", "ConnectionStrings:Default saknas")]
    [InlineData("Auth:WebUrl", "Auth:WebUrl saknas")]
    [InlineData("Email:User", "Email:User saknas")]
    public void Startar_inte_i_produktion_utan_inställningen(string setting, string expected)
    {
        using var factory = new ApiFactory().WithWebHostBuilder(b => b.UseSetting(setting, ""));

        var ex = Assert.Throws<OptionsValidationException>(() => factory.CreateClient());
        Assert.Contains(expected, ex.Message);
    }
}
