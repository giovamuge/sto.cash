using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StoCash.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceProcessedEmailMessagesWithMailboxCheckpoint : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MailboxCheckpoints",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Folder = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    UidValidity = table.Column<uint>(type: "INTEGER", nullable: false),
                    LastProcessedUid = table.Column<uint>(type: "INTEGER", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MailboxCheckpoints", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MailboxCheckpoints_Folder",
                table: "MailboxCheckpoints",
                column: "Folder",
                unique: true);

            // Preserve continuity: seed one checkpoint per folder from the
            // highest UID already recorded in the old per-message log,
            // instead of dropping straight to "start from now" and silently
            // skipping any mail that arrived since the last processed UID.
            migrationBuilder.Sql("""
                INSERT INTO MailboxCheckpoints (Id, Folder, UidValidity, LastProcessedUid, UpdatedAt)
                SELECT
                    lower(hex(randomblob(4)) || '-' || hex(randomblob(2)) || '-4' || substr(hex(randomblob(2)), 2)
                        || '-' || substr('89ab', abs(random()) % 4 + 1, 1) || substr(hex(randomblob(2)), 2) || '-' || hex(randomblob(6))),
                    Folder,
                    UidValidity,
                    MAX(Uid),
                    MAX(ProcessedAt)
                FROM ProcessedEmailMessages
                GROUP BY Folder, UidValidity;
                """);

            migrationBuilder.DropTable(
                name: "ProcessedEmailMessages");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MailboxCheckpoints");

            migrationBuilder.CreateTable(
                name: "ProcessedEmailMessages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Folder = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    ProcessedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    Uid = table.Column<uint>(type: "INTEGER", nullable: false),
                    UidValidity = table.Column<uint>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProcessedEmailMessages", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProcessedEmailMessages_Folder_UidValidity_Uid",
                table: "ProcessedEmailMessages",
                columns: new[] { "Folder", "UidValidity", "Uid" },
                unique: true);
        }
    }
}
