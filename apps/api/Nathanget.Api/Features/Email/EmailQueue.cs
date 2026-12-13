using System.Threading.Channels;

namespace Nathanget.Api.Features.Email;

/// <summary>
/// Kö för utgående mejl, så att en långsam mejlserver inte håller kvar svaret. Det döljer
/// också om ett mejl skickades: svarstiden avslöjar annars om adressen har ett konto.
/// Kön ligger i minnet – startar servern om får användaren begära en ny länk.
/// </summary>
public sealed class EmailQueue
{
    private readonly Channel<EmailMessage> _channel = Channel.CreateBounded<EmailMessage>(1_000);

    /// <summary>Returnerar <c>false</c> om kön är full.</summary>
    public bool TryEnqueue(EmailMessage message) => _channel.Writer.TryWrite(message);

    public IAsyncEnumerable<EmailMessage> ReadAllAsync(CancellationToken cancellationToken) =>
        _channel.Reader.ReadAllAsync(cancellationToken);
}

public sealed class EmailWorker(EmailQueue queue, IEmailSender sender, ILogger<EmailWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var message in queue.ReadAllAsync(stoppingToken))
        {
            try
            {
                await sender.SendAsync(message, stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                // Ett mejl som inte går iväg får inte stoppa kön. Adressen loggas inte.
                logger.LogError(ex, "Kunde inte skicka mejlet \"{Subject}\"", message.Subject);
            }
        }
    }
}

public static class EmailServices
{
    public static IServiceCollection AddEmail(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var section = configuration.GetSection(EmailSettings.Section);

        if (environment.IsDevelopment() && string.IsNullOrEmpty(section[nameof(EmailSettings.User)]))
        {
            services.AddSingleton<IEmailSender, LogEmailSender>();
        }
        else
        {
            services.AddOptions<EmailSettings>()
                .Bind(section)
                .ValidateDataAnnotations()
                .ValidateOnStart();
            services.AddSingleton<IEmailSender, SmtpEmailSender>();
        }

        services.AddSingleton<EmailQueue>();
        services.AddHostedService<EmailWorker>();
        return services;
    }
}
