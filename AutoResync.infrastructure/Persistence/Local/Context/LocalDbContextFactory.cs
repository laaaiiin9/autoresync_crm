using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace AutoResync.infrastructure.Persistence.Local.Context;

/// <summary>
/// Enables EF Core CLI migration commands for LocalDbContext (SQL Server Express).
/// </summary>
public sealed class LocalDbContextFactory : IDesignTimeDbContextFactory<LocalDbContext>
{
    public LocalDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<LocalDbContext>();
        var connectionString = Environment.GetEnvironmentVariable("AUTORESYNC_LOCAL_CONNECTION")
            ?? "Data Source=.\\SQLLocal;Initial Catalog=AutoResync_Tenant_001;Integrated Security=True;Persist Security Info=False;Pooling=False;MultipleActiveResultSets=True;Encrypt=True;TrustServerCertificate=True;Command Timeout=0";

        optionsBuilder.UseSqlServer(connectionString, sql =>
            sql.MigrationsHistoryTable("__EFMigrationsHistory_Local"));

        return new LocalDbContext(optionsBuilder.Options);
    }
}
