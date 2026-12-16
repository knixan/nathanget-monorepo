using System.Collections.Concurrent;
using System.Data.Common;
using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Nathanget.Api.Data;
using Nathanget.Api.Features.Email;
using Testcontainers.PostgreSql;

namespace Nathanget.Tests;

/// <summary>
/// API:t mot en riktig PostgreSQL i Docker (Testcontainers), med migreringarna körda.
/// En container delas av alla klasser med [Collection(DatabaseCollection.Name)], så varje
/// test skapar egna användare. Övriga tester går att köra utan Docker.
/// </summary>
public sealed class DatabaseApiFactory : ApiFactory, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public FakeEmailSender Emails { get; } = new();
    private readonly RequestSqlLog _sql = new();

    protected override string ConnectionString => _postgres.GetConnectionString();

    public async ValueTask InitializeAsync()
    {
        await _postgres.StartAsync();
        await WithDb(db => db.Database.MigrateAsync());
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<IEmailSender>(Emails);
            services.AddSingleton<IStartupFilter, ClientIpFilter>();
            services.ConfigureDbContext<AppDbContext>(o => o.AddInterceptors(_sql));
        });
    }

    /// <summary>
    /// En egen "webbläsare" med egna cookies och egen IP-adress, så att testerna inte delar
    /// rate limit. https krävs: cookien är Secure.
    /// </summary>
    public HttpClient CreateBrowser() => CreateBrowser(this);

    /// <summary>Som <see cref="CreateBrowser()"/>, men mot en fabrik från <c>WithWebHostBuilder</c>.</summary>
    public static HttpClient CreateBrowser(WebApplicationFactory<Program> app)
    {
        var client = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
        });
        var ip = new IPAddress([10, .. Guid.NewGuid().ToByteArray()[..3]]);
        client.DefaultRequestHeaders.Add(ClientIpFilter.Header, ip.ToString());
        return client;
    }

    /// <summary>SQL som API:t har kört innan det svarade den här webbläsaren (inte bakgrundsjobben).</summary>
    public IReadOnlyList<string> SqlFor(HttpClient browser) =>
        _sql.For(browser.DefaultRequestHeaders.GetValues(ClientIpFilter.Header).Single());

    /// <summary>
    /// Väntar tills alla mejl som redan begärts är hanterade. Köerna är först in, först ut, så
    /// när ett mejl till en ny användare har kommit fram är allt före det klart. Gör att ett
    /// test kan visa att ett mejl <em>inte</em> skickades.
    /// </summary>
    public async Task WaitForEarlierEmailsAsync()
    {
        var last = TestUser.New();
        await last.RegisterAsync(CreateBrowser());
        await Emails.WaitForAsync(last.Email);
    }

    public async Task<T> WithDb<T>(Func<AppDbContext, Task<T>> action)
    {
        await using var scope = Services.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    public Task WithDb(Func<AppDbContext, Task> action) =>
        WithDb(async db =>
        {
            await action(db);
            return true;
        });

    /// <summary>TestServer har ingen riktig anslutning, så IP-adressen sätts från en header.</summary>
    private sealed class ClientIpFilter : IStartupFilter
    {
        public const string Header = "X-Test-Ip";

        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, nextMiddleware) =>
            {
                if (IPAddress.TryParse(context.Request.Headers[Header], out var ip))
                {
                    context.Connection.RemoteIpAddress = ip;
                }
                return nextMiddleware(context);
            });
            next(app);
        };
    }
}

/// <summary>Sparar SQL per IP-adress, alltså per <see cref="DatabaseApiFactory.CreateBrowser"/>.</summary>
public sealed class RequestSqlLog : DbCommandInterceptor
{
    private static readonly HttpContextAccessor Http = new();
    private readonly ConcurrentQueue<(string Ip, string Sql)> _log = new();

    public IReadOnlyList<string> For(string ip) => [.. _log.Where(l => l.Ip == ip).Select(l => l.Sql)];

    private void Add(DbCommand command)
    {
        if (Http.HttpContext?.Connection.RemoteIpAddress is { } ip)
        {
            _log.Enqueue((ip.ToString(), command.CommandText));
        }
    }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken ct = default)
    {
        Add(command);
        return base.ReaderExecutingAsync(command, eventData, result, ct);
    }

    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<int> result, CancellationToken ct = default)
    {
        Add(command);
        return base.NonQueryExecutingAsync(command, eventData, result, ct);
    }
}

[CollectionDefinition(Name)]
public sealed class DatabaseCollection : ICollectionFixture<DatabaseApiFactory>
{
    public const string Name = "Databas";
}

/// <summary>Sparar mejlen i stället för att skicka dem.</summary>
public sealed class FakeEmailSender : IEmailSender
{
    private readonly ConcurrentQueue<EmailMessage> _sent = new();

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        _sent.Enqueue(message);
        return Task.CompletedTask;
    }

    public IReadOnlyList<EmailMessage> SentTo(string email) => [.. _sent.Where(m => m.To == email)];

    /// <summary>Mejlen skickas i bakgrunden efter svaret, så testet måste vänta in dem.</summary>
    public async Task<EmailMessage> WaitForAsync(string email, int number = 1)
    {
        for (var i = 0; i < 250; i++)
        {
            if (SentTo(email) is var sent && sent.Count >= number)
            {
                return sent[number - 1];
            }
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }
        throw new TimeoutException($"Mejl nummer {number} till {email} kom aldrig.");
    }
}
