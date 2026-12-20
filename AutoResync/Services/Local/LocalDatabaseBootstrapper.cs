#if NET
using System;
using System.Data.Common;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using AutoResync.Configuration;
using AutoResync.DTOs.Platform;
using AutoResync.DTOs.Tenant;
using AutoResync.infrastructure.Persistence.Local.Context;
using AutoResync.infrastructure.Services.Local;
using AutoResync.Services.Api;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.Services.Local
{
    public static class LocalDatabaseBootstrapper
    {
        public static async Task<bool> InitializeAsync(
            ApiClient apiClient,
            CancellationToken cancellationToken = default)
        {
            string connectionString = AppSettings.LocalDatabaseConnection;
            if (string.IsNullOrWhiteSpace(connectionString)) return false;

            try
            {
                var appliedMigrations = await new LocalDatabaseProvisioningService()
                    .ApplyMigrationsAsync(connectionString, cancellationToken);

                if (apiClient == null) return true;

                PagedResultDto<BranchDto> page =
                    await apiClient.GetJsonAsync<PagedResultDto<BranchDto>>(
                        "api/branches?pageNumber=1&pageSize=100",
                        cancellationToken);

                if (page?.Items != null && page.Items.Count > 0)
                {
                    await UpsertBranchesAsync(connectionString, page.Items, cancellationToken);
                }

                if (!string.IsNullOrWhiteSpace(AppSettings.InstallationId))
                {
                    try
                    {
                        string version = Assembly.GetExecutingAssembly()
                            .GetName().Version?.ToString() ?? "0.0.0";
                        await apiClient.PostJsonAsync<object, object>(
                            "api/installations/heartbeat",
                            new
                            {
                                InstallationId = AppSettings.InstallationId,
                                AgentVersion = version,
                                LocalSchemaVersion = appliedMigrations.LastOrDefault()
                            },
                            cancellationToken);
                    }
                    catch
                    {
                        // Registration/revocation is reported by the API but
                        // must not prevent local CRM startup.
                    }
                }

                return true;
            }
            catch
            {
                // Local provisioning is deliberately non-blocking. The
                // existing API path remains available until local setup works.
                return false;
            }
        }

        private static async Task UpsertBranchesAsync(
            string connectionString,
            System.Collections.Generic.IReadOnlyList<BranchDto> branches,
            CancellationToken cancellationToken)
        {
            var options = new DbContextOptionsBuilder<LocalDbContext>()
                .UseSqlServer(connectionString, sql =>
                    sql.MigrationsHistoryTable("__EFMigrationsHistory_Local"))
                .Options;

            await using var db = new LocalDbContext(options);
            await using var connection = db.Database.GetDbConnection();
            await connection.OpenAsync(cancellationToken);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

            await ExecuteAsync(
                connection,
                transaction,
                "SET IDENTITY_INSERT dbo.Branches ON;",
                cancellationToken);

            foreach (BranchDto branch in branches)
            {
                await using var command = connection.CreateCommand();
                command.Transaction = transaction;
                command.CommandText = @"
IF EXISTS (SELECT 1 FROM dbo.Branches WHERE Id = @Id)
    UPDATE dbo.Branches
    SET Name = @Name, Code = @Code, Address = @Address,
        ContactNumber = @ContactNumber, Email = @Email,
        IsActive = @IsActive, IsDeleted = 0,
        LastSyncedAt = SYSUTCDATETIME(), UpdatedAt = SYSUTCDATETIME()
    WHERE Id = @Id;
ELSE
    INSERT INTO dbo.Branches
        (Id, Name, Code, Address, ContactNumber, Email, IsActive,
         CreatedAt, IsDeleted, SyncId, LastSyncedAt)
    VALUES
        (@Id, @Name, @Code, @Address, @ContactNumber, @Email, @IsActive,
         SYSUTCDATETIME(), 0, NEWID(), SYSUTCDATETIME());";

                AddParameter(command, "@Id", branch.Id);
                AddParameter(command, "@Name", branch.Name ?? string.Empty);
                AddParameter(command, "@Code", branch.Code ?? string.Empty);
                AddParameter(command, "@Address", branch.Address ?? string.Empty);
                AddParameter(command, "@ContactNumber", branch.ContactNumber ?? string.Empty);
                AddParameter(command, "@Email", (object)branch.Email ?? DBNull.Value);
                AddParameter(command, "@IsActive", branch.IsActive);
                await command.ExecuteNonQueryAsync(cancellationToken);
            }

            await ExecuteAsync(
                connection,
                transaction,
                "SET IDENTITY_INSERT dbo.Branches OFF;",
                cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        private static async Task ExecuteAsync(
            DbConnection connection,
            DbTransaction transaction,
            string sql,
            CancellationToken cancellationToken)
        {
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = sql;
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        private static void AddParameter(
            DbCommand command,
            string name,
            object value)
        {
            var parameter = command.CreateParameter();
            parameter.ParameterName = name;
            parameter.Value = value ?? DBNull.Value;
            command.Parameters.Add(parameter);
        }
    }
}
#endif
