-- AutoResync cloud tenant cleanup
-- Clears CRM/business dummy data from ONE cloud tenant database while keeping
-- logins, roles, permissions, branches, and the owner/employee records intact.
--
-- Run this against each cloud tenant database (for example db88788, db88787,
-- db88500) using your hosting SQL console or SQL Server Management Studio.
-- It does NOT drop tables, does NOT change the schema, and does NOT delete Users.
--
-- Preserved: Users, Roles, Permissions, RolePermissions, UserRoles, UserBranches,
--            RefreshTokens, Employees (owner/login-linked), Branches (MAIN),
--            LoyaltyPrograms, __EFMigrationsHistory_Tenant.
-- Cleared:   Customers, Vehicles, RepairJobs, Payments, Inquiries, Feedback,
--            Loyalty accounts/transactions, equipment, notifications, audit logs,
--            and sync queues/conflicts/metadata.

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @targets TABLE (TableName sysname NOT NULL PRIMARY KEY);

INSERT INTO @targets (TableName) VALUES
    (N'CustomerFeedback'),
    (N'CustomerInquiries'),
    (N'CustomerLoyaltyAccounts'),
    (N'Customers'),
    (N'DiscountPromotions'),
    (N'Equipment'),
    (N'EquipmentMaintenance'),
    (N'EquipmentRequestItems'),
    (N'EquipmentRequests'),
    (N'EquipmentTransactions'),
    (N'LoyaltyTransactions'),
    (N'Notifications'),
    (N'PaymentDetails'),
    (N'Payments'),
    (N'Receipts'),
    (N'RepairApprovals'),
    (N'RepairJobAssignments'),
    (N'RepairJobServices'),
    (N'RepairJobs'),
    (N'RepairStatusHistory'),
    (N'RetentionStrategyDocs'),
    (N'SyncConflicts'),
    (N'SyncInbox'),
    (N'SyncMetadata'),
    (N'SyncOutbox'),
    (N'TenantAuditLogs'),
    (N'Vehicles');

DECLARE @sql nvarchar(max) = N'';

BEGIN TRY
    BEGIN TRANSACTION;

    -- Disable foreign keys so tables can be cleared in any order.
    SELECT @sql = N''
    SELECT @sql += N'ALTER TABLE ' + QUOTENAME(SCHEMA_NAME(t.schema_id)) + N'.' + QUOTENAME(t.name)
                 + N' NOCHECK CONSTRAINT ALL;' + CHAR(10)
    FROM sys.tables t
    WHERE t.is_ms_shipped = 0;

    EXEC sp_executesql @sql;

    -- Delete only the business/data tables that exist in this database.
    SET @sql = N'';
    SELECT @sql += N'DELETE FROM ' + QUOTENAME(SCHEMA_NAME(t.schema_id)) + N'.' + QUOTENAME(t.name)
                 + N';' + CHAR(10)
    FROM sys.tables t
    INNER JOIN @targets x ON x.TableName = t.name
    WHERE t.is_ms_shipped = 0;

    IF LEN(@sql) > 0
        EXEC sp_executesql @sql;

    -- Reset identities of the cleared tables so new records start from Id 1.
    SET @sql = N'';
    SELECT @sql += N'DBCC CHECKIDENT('''
                 + QUOTENAME(SCHEMA_NAME(t.schema_id)) + N'.' + QUOTENAME(t.name)
                 + N''', RESEED, 0) WITH NO_INFOMSGS;' + CHAR(10)
    FROM sys.tables t
    INNER JOIN @targets x ON x.TableName = t.name
    WHERE t.is_ms_shipped = 0
      AND OBJECTPROPERTY(t.object_id, 'TableHasIdentity') = 1;

    IF LEN(@sql) > 0
        EXEC sp_executesql @sql;

    -- Remove demo-only mechanics and extra demo branches seeded by --seed-demo.
    IF OBJECT_ID(N'dbo.Employees', N'U') IS NOT NULL
        EXEC(N'DELETE FROM dbo.Employees WHERE UserId IS NULL AND EmployeeCode LIKE ''SEED-EMP-%'';');

    IF OBJECT_ID(N'dbo.Branches', N'U') IS NOT NULL
        EXEC(N'DELETE FROM dbo.Branches WHERE Code IN (N''BR-NORTH'', N''BR-SOUTH'') AND Id NOT IN (SELECT BranchId FROM dbo.UserBranches);');

    -- Re-enable and validate every foreign key.
    SET @sql = N'';
    SELECT @sql += N'ALTER TABLE ' + QUOTENAME(SCHEMA_NAME(t.schema_id)) + N'.' + QUOTENAME(t.name)
                 + N' WITH CHECK CHECK CONSTRAINT ALL;' + CHAR(10)
    FROM sys.tables t
    WHERE t.is_ms_shipped = 0;

    EXEC sp_executesql @sql;

    COMMIT TRANSACTION;
    PRINT N'Cloud tenant business data cleared. Users, roles, and branches were preserved.';
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;

    DECLARE @msg nvarchar(2048) = ERROR_MESSAGE();
    DECLARE @line int = ERROR_LINE();
    RAISERROR(N'Cleanup failed at line %d: %s', 16, 1, @line, @msg);
END CATCH;
