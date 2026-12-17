using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoResync.infrastructure.Persistence.Local.Migrations
{
    /// <inheritdoc />
    public partial class AddLocalInquiryFollowUp : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "FollowUpCount",
                table: "CustomerInquiries",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "FollowUpDate",
                table: "CustomerInquiries",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastFollowedUpAt",
                table: "CustomerInquiries",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FollowUpCount",
                table: "CustomerInquiries");

            migrationBuilder.DropColumn(
                name: "FollowUpDate",
                table: "CustomerInquiries");

            migrationBuilder.DropColumn(
                name: "LastFollowedUpAt",
                table: "CustomerInquiries");
        }
    }
}
