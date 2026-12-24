using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StoCash.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class PaymentCodes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "PaymentCodeId",
                table: "Payments",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Reference",
                table: "Payments",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PaymentCodes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    OwnerUserId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Code = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Title = table.Column<string>(type: "TEXT", maxLength: 140, nullable: false),
                    Amount = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    Currency = table.Column<string>(type: "TEXT", maxLength: 3, nullable: false),
                    PayoutAccountId = table.Column<Guid>(type: "TEXT", nullable: true),
                    MaxQuantity = table.Column<int>(type: "INTEGER", nullable: false),
                    ValidUntil = table.Column<long>(type: "INTEGER", nullable: true),
                    MaxPayments = table.Column<int>(type: "INTEGER", nullable: true),
                    IssuedCount = table.Column<int>(type: "INTEGER", nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<long>(type: "INTEGER", nullable: false),
                    UpdatedAt = table.Column<long>(type: "INTEGER", nullable: false),
                    Version = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentCodes", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Payments_PaymentCodeId_Reference",
                table: "Payments",
                columns: new[] { "PaymentCodeId", "Reference" },
                unique: true,
                filter: "\"PaymentCodeId\" IS NOT NULL AND \"Reference\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Payments_PaymentCodeId_Status",
                table: "Payments",
                columns: new[] { "PaymentCodeId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_PaymentCodes_OwnerUserId_Code",
                table: "PaymentCodes",
                columns: new[] { "OwnerUserId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaymentCodes_OwnerUserId_CreatedAt_Id",
                table: "PaymentCodes",
                columns: new[] { "OwnerUserId", "CreatedAt", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PaymentCodes");

            migrationBuilder.DropIndex(
                name: "IX_Payments_PaymentCodeId_Reference",
                table: "Payments");

            migrationBuilder.DropIndex(
                name: "IX_Payments_PaymentCodeId_Status",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "PaymentCodeId",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "Reference",
                table: "Payments");
        }
    }
}
