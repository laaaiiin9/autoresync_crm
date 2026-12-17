namespace AutoResync.domain.Interfaces.Services;

public interface ITenantConnectionResolver
{
    Task<string> GetConnectionStringAsync(int tenantId, CancellationToken cancellationToken = default);
    string ProtectConnectionString(string plainConnectionString);
    string UnprotectConnectionString(string protectedConnectionString);
}
