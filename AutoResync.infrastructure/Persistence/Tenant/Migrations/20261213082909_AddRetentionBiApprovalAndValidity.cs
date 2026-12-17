using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoResync.infrastructure.Persistence.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class AddRetentionBiApprovalAndValidity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ApprovalRemarks",
                table: "LoyaltyPrograms",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ApprovalStatus",
                table: "LoyaltyPrograms",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "ApprovedAt",
                table: "LoyaltyPrograms",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ApprovedByName",
                table: "LoyaltyPrograms",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ApprovedByUserId",
                table: "LoyaltyPrograms",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BiBasis",
                table: "LoyaltyPrograms",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BiFinding",
                table: "LoyaltyPrograms",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExpectedOutcome",
                table: "LoyaltyPrograms",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProposedByName",
                table: "LoyaltyPrograms",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ValidFrom",
                table: "LoyaltyPrograms",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<DateTime>(
                name: "ValidUntil",
                table: "LoyaltyPrograms",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ApprovalRemarks",
                table: "DiscountPromotions",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ApprovalStatus",
                table: "DiscountPromotions",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "ApprovedAt",
                table: "DiscountPromotions",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ApprovedByName",
                table: "DiscountPromotions",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ApprovedByUserId",
                table: "DiscountPromotions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BiBasis",
                table: "DiscountPromotions",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BiFinding",
                table: "DiscountPromotions",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExpectedOutcome",
                table: "DiscountPromotions",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProposedByName",
                table: "DiscountPromotions",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ApprovalRemarks",
                table: "LoyaltyPrograms");

            migrationBuilder.DropColumn(
                name: "ApprovalStatus",
                table: "LoyaltyPrograms");

            migrationBuilder.DropColumn(
                name: "ApprovedAt",
                table: "LoyaltyPrograms");

            migrationBuilder.DropColumn(
                name: "ApprovedByName",
                table: "LoyaltyPrograms");

            migrationBuilder.DropColumn(
                name: "ApprovedByUserId",
                table: "LoyaltyPrograms");

            migrationBuilder.DropColumn(
                name: "BiBasis",
                table: "LoyaltyPrograms");

            migrationBuilder.DropColumn(
                name: "BiFinding",
                table: "LoyaltyPrograms");

            migrationBuilder.DropColumn(
                name: "ExpectedOutcome",
                table: "LoyaltyPrograms");

            migrationBuilder.DropColumn(
                name: "ProposedByName",
                table: "LoyaltyPrograms");

            migrationBuilder.DropColumn(
                name: "ValidFrom",
                table: "LoyaltyPrograms");

            migrationBuilder.DropColumn(
                name: "ValidUntil",
                table: "LoyaltyPrograms");

            migrationBuilder.DropColumn(
                name: "ApprovalRemarks",
                table: "DiscountPromotions");

            migrationBuilder.DropColumn(
                name: "ApprovalStatus",
                table: "DiscountPromotions");

            migrationBuilder.DropColumn(
                name: "ApprovedAt",
                table: "DiscountPromotions");

            migrationBuilder.DropColumn(
                name: "ApprovedByName",
                table: "DiscountPromotions");

            migrationBuilder.DropColumn(
                name: "ApprovedByUserId",
                table: "DiscountPromotions");

            migrationBuilder.DropColumn(
                name: "BiBasis",
                table: "DiscountPromotions");

            migrationBuilder.DropColumn(
                name: "BiFinding",
                table: "DiscountPromotions");

            migrationBuilder.DropColumn(
                name: "ExpectedOutcome",
                table: "DiscountPromotions");

            migrationBuilder.DropColumn(
                name: "ProposedByName",
                table: "DiscountPromotions");
        }
    }
}
