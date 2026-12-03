using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Nathanget.Tests;

/// <summary>
/// Startar API:t i minnet. Databasen pekar på en port där ingen lyssnar, så testerna
/// här kräver ingen PostgreSQL. (Tester mot riktig databas kommer i #49 med Testcontainers.)
/// </summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    public const string UnreachableDb =
        "Host=127.0.0.1;Port=1;Database=finns_inte;Username=x;Password=x;Timeout=2";

    protected virtual string Environment => "Production";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(Environment);
        builder.UseSetting("ConnectionStrings:Default", UnreachableDb);
    }
}

public class DevelopmentApiFactory : ApiFactory
{
    protected override string Environment => "Development";
}
