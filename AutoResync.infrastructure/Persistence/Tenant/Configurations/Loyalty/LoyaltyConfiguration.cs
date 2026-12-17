using AutoResync.domain.Entities.Tenant.Loyalty;
using AutoResync.domain.Entities.Tenant.Notifications;
using AutoResync.domain.Entities.Tenant.Synchronization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AutoResync.infrastructure.Persistence.Tenant.Configurations.Loyalty;

public sealed class LoyaltyProgramConfiguration : IEntityTypeConfiguration<LoyaltyProgram>
{
    public void Configure(EntityTypeBuilder<LoyaltyProgram> builder)
    {
        builder.ToTable("LoyaltyPrograms");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name).IsRequired().HasMaxLength(150);
        builder.Property(x => x.Description).HasMaxLength(1000);
    }
}

public sealed class CustomerLoyaltyAccountConfiguration : IEntityTypeConfiguration<CustomerLoyaltyAccount>
{
    public void Configure(EntityTypeBuilder<CustomerLoyaltyAccount> builder)
    {
        builder.ToTable("CustomerLoyaltyAccounts");
        builder.HasKey(x => x.Id);

        builder.HasIndex(x => new { x.CustomerId, x.LoyaltyProgramId }).IsUnique();
    }
}

public sealed class LoyaltyTransactionConfiguration : IEntityTypeConfiguration<LoyaltyTransaction>
{
    public void Configure(EntityTypeBuilder<LoyaltyTransaction> builder)
    {
        builder.ToTable("LoyaltyTransactions");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.TransactionType).IsRequired().HasMaxLength(50);
        builder.Property(x => x.Remarks).HasMaxLength(500);
        builder.HasIndex(x => new { x.CustomerLoyaltyAccountId, x.OccurredAt });
    }
}

public sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notifications");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.NotificationType).IsRequired().HasMaxLength(100);
        builder.Property(x => x.Title).IsRequired().HasMaxLength(200);
        builder.Property(x => x.Message).IsRequired().HasMaxLength(1000);
        builder.Property(x => x.DeliveryStatus).IsRequired().HasMaxLength(50);

        builder.HasIndex(x => new { x.RecipientUserId, x.IsRead });
    }
}

public sealed class TenantAuditLogConfiguration : IEntityTypeConfiguration<TenantAuditLog>
{
    public void Configure(EntityTypeBuilder<TenantAuditLog> builder)
    {
        builder.ToTable("TenantAuditLogs");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.ActorEmail).HasMaxLength(256);
        builder.Property(x => x.Action).IsRequired().HasMaxLength(150);
        builder.Property(x => x.EntityName).IsRequired().HasMaxLength(150);
        builder.Property(x => x.EntityId).HasMaxLength(100);
        builder.Property(x => x.Details).HasMaxLength(2000);

        builder.HasIndex(x => x.OccurredAt);
    }
}

public sealed class SyncOutboxConfiguration : IEntityTypeConfiguration<SyncOutbox>
{
    public void Configure(EntityTypeBuilder<SyncOutbox> builder)
    {
        builder.ToTable("SyncOutbox");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.EntityName).IsRequired().HasMaxLength(100);
        builder.Property(x => x.Operation).IsRequired().HasMaxLength(50);
        builder.Property(x => x.PayloadJson).IsRequired();
        builder.Property(x => x.LastError).HasMaxLength(1000);

        builder.HasIndex(x => x.EventId).IsUnique();
        builder.HasIndex(x => new { x.Status, x.OccurredAt });
    }
}

public sealed class SyncInboxConfiguration : IEntityTypeConfiguration<SyncInbox>
{
    public void Configure(EntityTypeBuilder<SyncInbox> builder)
    {
        builder.ToTable("SyncInbox");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.EntityName).IsRequired().HasMaxLength(100);
        builder.Property(x => x.Operation).IsRequired().HasMaxLength(50);
        builder.Property(x => x.PayloadJson).IsRequired();
        builder.Property(x => x.ErrorMessage).HasMaxLength(1000);

        builder.HasIndex(x => x.EventId).IsUnique();
    }
}

public sealed class SyncConflictConfiguration : IEntityTypeConfiguration<SyncConflict>
{
    public void Configure(EntityTypeBuilder<SyncConflict> builder)
    {
        builder.ToTable("SyncConflicts");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.EntityName).IsRequired().HasMaxLength(100);
        builder.Property(x => x.LocalPayloadJson).IsRequired();
        builder.Property(x => x.CloudPayloadJson).IsRequired();
        builder.Property(x => x.ConflictReason).IsRequired().HasMaxLength(500);
        builder.Property(x => x.ResolutionStrategy).HasMaxLength(100);

        builder.HasIndex(x => new { x.IsResolved, x.CreatedAt });
    }
}

public sealed class SyncMetadataConfiguration : IEntityTypeConfiguration<SyncMetadata>
{
    public void Configure(EntityTypeBuilder<SyncMetadata> builder)
    {
        builder.ToTable("SyncMetadata");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.NodeIdentifier).IsRequired().HasMaxLength(150);
        builder.Property(x => x.LastSyncStatus).IsRequired().HasMaxLength(50);
        builder.Property(x => x.LastError).HasMaxLength(1000);

        builder.HasIndex(x => x.NodeIdentifier).IsUnique();
    }
}
