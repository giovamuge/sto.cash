using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StoCash.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddOwnerToPaymentsAndSources : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "OwnerUserId",
                table: "Payments",
                type: "TEXT",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "OwnerUserId",
                table: "NotificationSources",
                type: "TEXT",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateIndex(
                name: "IX_Payments_OwnerUserId_Status",
                table: "Payments",
                columns: new[] { "OwnerUserId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_NotificationSources_OwnerUserId",
                table: "NotificationSources",
                column: "OwnerUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Payments_OwnerUserId_Status",
                table: "Payments");

            migrationBuilder.DropIndex(
                name: "IX_NotificationSources_OwnerUserId",
                table: "NotificationSources");

            migrationBuilder.DropColumn(
                name: "OwnerUserId",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "OwnerUserId",
                table: "NotificationSources");
        }
    }
}
