using Microsoft.EntityFrameworkCore;

namespace Nathanget.Api.Data;

/// <summary>
/// Databasen. Identity-tabeller och profilfält läggs till i #49/#50.
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options);
