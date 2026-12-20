using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoResync.infrastructure.Persistence.Platform.Migrations
{
    /// <inheritdoc />
    public partial class AddTenantDatabaseEndpoints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TenantDatabaseEndpoints",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    Environment = table.Column<int>(type: "int", nullable: false),
                    DatabaseName = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    ServerHost = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    EncryptedConnectionString = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    IsProvisioned = table.Column<bool>(type: "bit", nullable: false),
                    ProvisionedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CurrentSchemaVersion = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TenantDatabaseEndpoints", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TenantDatabaseEndpoints_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TenantInstallations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    InstallationId = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    DeviceName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    AgentVersion = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    RegisteredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastSeenAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastSyncAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LocalSchemaVersion = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RevokedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TenantInstallations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TenantInstallations_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            // Preserve existing tenant connections as cloud endpoints.
            migrationBuilder.Sql(@"
INSERT INTO dbo.TenantDatabaseEndpoints
    (TenantId, Environment, DatabaseName, ServerHost,
     EncryptedConnectionString, IsProvisioned, ProvisionedAt,
     CurrentSchemaVersion, CreatedAt, CreatedBy)
SELECT
    c.TenantId, 1, c.DatabaseName, c.ServerHost,
    c.EncryptedConnectionString, c.IsProvisioned, c.ProvisionedAt,
    c.CurrentSchemaVersion, SYSUTCDATETIME(), c.CreatedBy
FROM dbo.TenantDatabaseConnections c
WHERE NOT EXISTS
(
    SELECT 1
    FROM dbo.TenantDatabaseEndpoints e
    WHERE e.TenantId = c.TenantId
      AND e.Environment = 1
);");

            migrationBuilder.CreateIndex(
                name: "IX_TenantDatabaseEndpoints_DatabaseName",
                table: "TenantDatabaseEndpoints",
                column: "DatabaseName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TenantDatabaseEndpoints_TenantId_Environment",
                table: "TenantDatabaseEndpoints",
                columns: new[] { "TenantId", "Environment" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TenantInstallations_TenantId_InstallationId",
                table: "TenantInstallations",
                columns: new[] { "TenantId", "InstallationId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TenantDatabaseEndpoints");

            migrationBuilder.DropTable(
                name: "TenantInstallations");
        }
    }
}
