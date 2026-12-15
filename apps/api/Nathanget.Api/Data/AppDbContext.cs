using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Nathanget.Api.Rules;

namespace Nathanget.Api.Data;

/// <summary>
/// Databasen med Identity-tabellerna (utan roller – de läggs till när de behövs).
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityUserContext<AppUser, Guid>(options)
{
    public const string UsernameIndex = "UserNameIndex";
    public const string EmailIndex = "EmailIndex";

    public DbSet<PendingRegistration> PendingRegistrations => Set<PendingRegistration>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AppUser>(user =>
        {
            user.Property(u => u.FirstName).HasMaxLength(UserLimits.MaxFirstNameLength);
            user.Property(u => u.SexAssignedAtBirth).HasMaxLength(20);
            user.Property(u => u.Avatar).HasMaxLength(20);
            user.Property(u => u.City).HasMaxLength(ProfileLimits.MaxCityLength);
            user.Property(u => u.County).HasMaxLength(30);
            user.Property(u => u.Bio).HasMaxLength(ProfileLimits.MaxBioLength);
            user.Property(u => u.FavoriteMusic).HasMaxLength(ProfileLimits.MaxFavoriteLength);
            user.Property(u => u.FavoriteMovies).HasMaxLength(ProfileLimits.MaxFavoriteLength);
            user.Property(u => u.FavoriteBooks).HasMaxLength(ProfileLimits.MaxFavoriteLength);
            user.Property(u => u.FavoriteGames).HasMaxLength(ProfileLimits.MaxFavoriteLength);
            user.Property(u => u.Interests).HasDefaultValueSql("'{}'");

            // Identity gör bara smeknamnet unikt i databasen. RequireUniqueEmail är en fråga
            // före INSERT, så två samtidiga registreringar kunde annars få samma e-post.
            user.HasIndex(u => u.NormalizedUserName).HasDatabaseName(UsernameIndex).IsUnique();
            user.HasIndex(u => u.NormalizedEmail).HasDatabaseName(EmailIndex).IsUnique();
        });

        builder.Entity<PendingRegistration>(pending =>
        {
            pending.Property(p => p.Email).HasMaxLength(UserLimits.MaxEmailLength);
            pending.Property(p => p.Username).HasMaxLength(UserLimits.MaxUsernameLength);
            pending.Property(p => p.FirstName).HasMaxLength(UserLimits.MaxFirstNameLength);
            pending.Property(p => p.SexAssignedAtBirth).HasMaxLength(20);

            // Registreringen skriver med ON CONFLICT ("Email"), som kräver ett unikt index.
            pending.HasIndex(p => p.Email).IsUnique();
            // Städningen letar efter gamla rader.
            pending.HasIndex(p => p.CreatedAt);
        });
    }
}
