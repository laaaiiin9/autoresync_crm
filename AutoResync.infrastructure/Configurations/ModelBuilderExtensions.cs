using System.Linq.Expressions;
using AutoResync.domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace AutoResync.infrastructure.Configurations;

/// <summary>
/// Shared EF Core model configuration helpers for soft-delete query filters,
/// default decimal precision, safe delete behaviors, and UTC audit stamping.
/// </summary>
public static class ModelBuilderExtensions
{
    public static void ApplyGlobalConventions(this ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            // 1. Apply global soft-delete query filter (!IsDeleted) to every ISoftDeletable entity.
            if (typeof(ISoftDeletable).IsAssignableFrom(entityType.ClrType))
            {
                var parameter = Expression.Parameter(entityType.ClrType, "e");
                var property = Expression.Property(parameter, nameof(ISoftDeletable.IsDeleted));
                var condition = Expression.Equal(property, Expression.Constant(false));
                var lambda = Expression.Lambda(condition, parameter);

                modelBuilder.Entity(entityType.ClrType).HasQueryFilter(lambda);
            }

            // 2. Enforce consistent decimal(18,2) precision across all monetary/rate properties.
            foreach (var property in entityType.GetProperties())
            {
                if (property.ClrType == typeof(decimal) || property.ClrType == typeof(decimal?))
                {
                    if (property.GetPrecision() is null && property.GetScale() is null)
                    {
                        property.SetPrecision(18);
                        property.SetScale(2);
                    }
                }
            }

            // 3. Default all foreign keys to Restrict delete behavior to prevent accidental
            //    cascading deletes of historical/financial records and SQL Server multiple cascade path errors.
            foreach (var foreignKey in entityType.GetForeignKeys())
            {
                if (foreignKey.DeleteBehavior == DeleteBehavior.Cascade)
                {
                    foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
                }
            }

            // 4. Add a unique index on SyncId for all ISynchronizable entities.
            if (typeof(ISynchronizable).IsAssignableFrom(entityType.ClrType))
            {
                modelBuilder.Entity(entityType.ClrType)
                    .HasIndex(nameof(ISynchronizable.SyncId))
                    .IsUnique();
            }
        }
    }

    public static void ApplyAuditTimestamps(this ChangeTracker changeTracker)
    {
        var utcNow = DateTime.UtcNow;

        foreach (var entry in changeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = utcNow;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = utcNow;
            }
        }
    }
}
