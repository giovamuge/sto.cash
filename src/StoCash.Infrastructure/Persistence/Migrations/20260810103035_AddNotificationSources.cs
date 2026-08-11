using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StoCash.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddNotificationSources : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "NotificationSources",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    DisplayName = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    SenderPattern = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    FilterFormat = table.Column<int>(type: "INTEGER", nullable: false),
                    State = table.Column<int>(type: "INTEGER", nullable: false),
                    VerificationCode = table.Column<string>(type: "TEXT", maxLength: 16, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    VerifiedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotificationSources", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_NotificationSources_VerificationCode",
                table: "NotificationSources",
                column: "VerificationCode",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "NotificationSources");
        }
    }
}
