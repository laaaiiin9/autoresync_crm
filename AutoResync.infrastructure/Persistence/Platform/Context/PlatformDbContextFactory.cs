using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace AutoResync.infrastructure.Persistence.Platform.Context;

/// <summary>
/// Enables EF Core CLI migration commands for PlatformDbContext without needing a running host.
/// </summary>
public sealed class PlatformDbContextFactory : IDesignTimeDbContextFactory<PlatformDbContext>
{
    public PlatformDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<PlatformDbContext>();
        var connectionString = Environment.GetEnvironmentVariable("AUTORESYNC_PLATFORM_CONNECTION")
            ?? "Data Source=.\\SQLLocal;Initial Catalog=AutoResync_PlatformDB;Integrated Security=True;Persist Security Info=False;Pooling=False;MultipleActiveResultSets=True;Encrypt=True;TrustServerCertificate=True;Command Timeout=0";

        optionsBuilder.UseSqlServer(connectionString, sql =>
            sql.MigrationsHistoryTable("__EFMigrationsHistory_Platform"));

        return new PlatformDbContext(optionsBuilder.Options);
    }
}
