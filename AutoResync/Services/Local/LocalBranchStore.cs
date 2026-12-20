#if NET
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AutoResync.Configuration;
using AutoResync.Controls.Modals;
using AutoResync.infrastructure.Persistence.Local.Context;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.Services.Local
{
    public static class LocalBranchStore
    {
        public static async Task<List<LookupItem>> GetLookupAsync(
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(AppSettings.LocalDatabaseConnection))
                return new List<LookupItem>();

            try
            {
                var options = new DbContextOptionsBuilder<LocalDbContext>()
                    .UseSqlServer(
                        AppSettings.LocalDatabaseConnection,
                        sql => sql.MigrationsHistoryTable("__EFMigrationsHistory_Local"))
                    .Options;

                await using var db = new LocalDbContext(options);
                if (!await db.Database.CanConnectAsync(cancellationToken))
                    return new List<LookupItem>();

                return await db.Branches
                    .AsNoTracking()
                    .Where(x => !x.IsDeleted && x.IsActive)
                    .OrderBy(x => x.Name)
                    .Select(x => new LookupItem
                    {
                        Value = x.Id.ToString(),
                        Label = x.Name + " (" + x.Code + ")"
                    })
                    .ToListAsync(cancellationToken);
            }
            catch
            {
                return new List<LookupItem>();
            }
        }
    }
}
#endif
