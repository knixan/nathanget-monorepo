using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Nathanget.Tests;

/// <summary>
/// Startar API:t i minnet. Databasen pekar på en port där ingen lyssnar, så testerna
/// här kräver ingen PostgreSQL. Tester mot en riktig databas använder
/// <see cref="DatabaseApiFactory"/>.
/// </summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    public const string UnreachableDb =
        "Host=127.0.0.1;Port=1;Database=finns_inte;Username=x;Password=x;Timeout=2";

    protected virtual string Environment => "Production";
    protected virtual string ConnectionString => UnreachableDb;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(Environment);
        builder.UseSetting("ConnectionStrings:Default", ConnectionString);
        UseRequiredSettings(builder);
    }

    /// <summary>Det som utöver databasen måste finnas för att API:t ska starta i Production.</summary>
    public static void UseRequiredSettings(IWebHostBuilder builder)
    {
        builder.UseSetting("Auth:WebUrl", "https://nathanget.test");
        builder.UseSetting("Email:User", "test@nathanget.test");
        builder.UseSetting("Email:Password", "x");
    }
}

public class DevelopmentApiFactory : ApiFactory
{
    protected override string Environment => "Development";
}
