using System.Diagnostics;
using AutoResync.domain.Interfaces.Services;
using Microsoft.Data.SqlClient;

namespace AutoResync.infrastructure.Services.Platform;

public sealed class TenantDatabaseHealthService : ITenantDatabaseHealthService
{
    private readonly ITenantConnectionResolver _connectionResolver;

    public TenantDatabaseHealthService(ITenantConnectionResolver connectionResolver)
    {
        _connectionResolver = connectionResolver;
    }

    public async Task<TenantDatabaseHealthResult> CheckAsync(
        int tenantId,
        CancellationToken cancellationToken = default)
    {
        var connectionString = await _connectionResolver
            .GetConnectionStringAsync(tenantId, cancellationToken);

        var builder = new SqlConnectionStringBuilder(connectionString);
        builder.ConnectTimeout = Math.Min(
            builder.ConnectTimeout > 0 ? builder.ConnectTimeout : 5,
            5);

        var stopwatch = Stopwatch.StartNew();
        try
        {
            await using var connection = new SqlConnection(builder.ConnectionString);
            await connection.OpenAsync(cancellationToken);

            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT DB_NAME();";
            var databaseName = Convert.ToString(
                await command.ExecuteScalarAsync(cancellationToken));

            stopwatch.Stop();
            return new TenantDatabaseHealthResult(
                IsReachable: true,
                DatabaseName: databaseName ?? builder.InitialCatalog,
                ServerHost: builder.DataSource,
                CheckedAtUtc: DateTime.UtcNow,
                ElapsedMilliseconds: stopwatch.ElapsedMilliseconds,
                Error: null);
        }
        catch (Exception ex) when (ex is SqlException or InvalidOperationException)
        {
            stopwatch.Stop();
            return new TenantDatabaseHealthResult(
                IsReachable: false,
                DatabaseName: builder.InitialCatalog,
                ServerHost: builder.DataSource,
                CheckedAtUtc: DateTime.UtcNow,
                ElapsedMilliseconds: stopwatch.ElapsedMilliseconds,
                Error: "Cloud database connectivity check failed.");
        }
    }
}
