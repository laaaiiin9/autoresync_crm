using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace AutoResync.infrastructure.Persistence.Tenant.Context;

/// <summary>
/// Enables EF Core CLI migration commands for TenantDbContext against a template/dev tenant database.
/// </summary>
public sealed class TenantDbContextFactory : IDesignTimeDbContextFactory<TenantDbContext>
{
    public TenantDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<TenantDbContext>();
        var connectionString = Environment.GetEnvironmentVariable("AUTORESYNC_TENANT_CONNECTION")
            ?? "Data Source=.\\SQLLocal;Initial Catalog=AutoResync_Tenant_Template;Integrated Security=True;Persist Security Info=False;Pooling=False;MultipleActiveResultSets=True;Encrypt=True;TrustServerCertificate=True;Command Timeout=0";

        optionsBuilder.UseSqlServer(connectionString, sql =>
            sql.MigrationsHistoryTable("__EFMigrationsHistory_Tenant"));

        return new TenantDbContext(optionsBuilder.Options);
    }
}
