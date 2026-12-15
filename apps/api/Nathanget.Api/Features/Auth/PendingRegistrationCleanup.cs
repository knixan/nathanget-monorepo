using Microsoft.EntityFrameworkCore;
using Nathanget.Api.Data;
using Nathanget.Api.Rules;

namespace Nathanget.Api.Features.Auth;

/// <summary>Raderar registreringar som aldrig bekräftades, så att uppgifterna inte sparas i onödan.</summary>
public sealed class PendingRegistrationCleanup(AppDbContext db, TimeProvider time)
{
    /// <summary>Registreringar från den här tidpunkten eller tidigare gäller inte längre.</summary>
    public static DateTimeOffset ExpiredAt(DateTimeOffset now) => now.AddDays(-UserLimits.PendingRegistrationDays);

    public Task<int> DeleteExpiredAsync(CancellationToken ct)
    {
        var expired = ExpiredAt(time.GetUtcNow());
        return db.PendingRegistrations.Where(p => p.CreatedAt <= expired).ExecuteDeleteAsync(ct);
    }
}

public sealed class PendingRegistrationCleanupWorker(
    IServiceScopeFactory scopes,
    TimeProvider time,
    ILogger<PendingRegistrationCleanupWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1), time);
        do
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var deleted = await scope.ServiceProvider.GetRequiredService<PendingRegistrationCleanup>()
                    .DeleteExpiredAsync(stoppingToken);
                if (deleted > 0)
                {
                    logger.LogInformation("Raderade {Count} obekräftade registreringar", deleted);
                }
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                // Databasen kan vara nere en stund. Nästa varv försöker igen.
                logger.LogError(ex, "Kunde inte radera gamla registreringar");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
