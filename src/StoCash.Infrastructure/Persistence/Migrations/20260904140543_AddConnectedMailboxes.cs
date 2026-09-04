using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StoCash.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddConnectedMailboxes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ConnectedMailboxId",
                table: "NotificationSources",
                type: "TEXT",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateTable(
                name: "ConnectedMailboxes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    OwnerUserId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Address = table.Column<string>(type: "TEXT", maxLength: 320, nullable: false),
                    Provider = table.Column<int>(type: "INTEGER", nullable: false),
                    IngestLocalPart = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    State = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    VerifiedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConnectedMailboxes", x => x.Id);
                });

            // Every distinct (owner, mailbox address) pair among the existing
            // sources becomes one ConnectedMailbox, and each source is pointed
            // at its own. A mailbox counts as connected if any of its sources
            // ever verified: a probe that came back is exactly the proof that
            // this mailbox's forwarding reaches StoCash.
            //
            // IngestLocalPart is left empty on purpose. Deriving it is an HMAC
            // keyed on Ingest:ServerKey, which SQL has neither the function nor
            // the key for, so IngestAddressBackfill fills it in at startup from
            // the id assigned here. Its unique index is filtered to match.
            migrationBuilder.Sql(
                """
                INSERT INTO ConnectedMailboxes
                    (Id, OwnerUserId, Address, Provider, IngestLocalPart,
                     State, CreatedAt, VerifiedAt)
                SELECT
                    upper(
                        hex(randomblob(4)) || '-' ||
                        hex(randomblob(2)) || '-4' ||
                        substr(hex(randomblob(2)), 2) || '-' ||
                        substr('89AB', (abs(random()) % 4) + 1, 1) ||
                        substr(hex(randomblob(2)), 2) || '-' ||
                        hex(randomblob(6))
                    ),
                    OwnerUserId,
                    MailboxAddress,
                    min(FilterFormat),
                    '',
                    max(CASE WHEN State = 1 THEN 1 ELSE 0 END),
                    min(CreatedAt),
                    min(VerifiedAt)
                FROM NotificationSources
                WHERE MailboxAddress <> ''
                GROUP BY OwnerUserId, MailboxAddress;
                """
            );

            migrationBuilder.Sql(
                """
                UPDATE NotificationSources
                SET ConnectedMailboxId = (
                    SELECT m.Id FROM ConnectedMailboxes m
                    WHERE m.OwnerUserId = NotificationSources.OwnerUserId
                      AND m.Address = NotificationSources.MailboxAddress
                )
                WHERE MailboxAddress <> '';
                """
            );

            migrationBuilder.DropColumn(
                name: "MailboxAddress",
                table: "NotificationSources");

            migrationBuilder.CreateIndex(
                name: "IX_NotificationSources_ConnectedMailboxId",
                table: "NotificationSources",
                column: "ConnectedMailboxId");

            migrationBuilder.CreateIndex(
                name: "IX_ConnectedMailboxes_IngestLocalPart",
                table: "ConnectedMailboxes",
                column: "IngestLocalPart",
                unique: true,
                filter: "\"IngestLocalPart\" <> ''");

            migrationBuilder.CreateIndex(
                name: "IX_ConnectedMailboxes_OwnerUserId",
                table: "ConnectedMailboxes",
                column: "OwnerUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ConnectedMailboxes_OwnerUserId_Address",
                table: "ConnectedMailboxes",
                columns: new[] { "OwnerUserId", "Address" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ConnectedMailboxes");

            migrationBuilder.DropIndex(
                name: "IX_NotificationSources_ConnectedMailboxId",
                table: "NotificationSources");

            migrationBuilder.DropColumn(
                name: "ConnectedMailboxId",
                table: "NotificationSources");

            migrationBuilder.AddColumn<string>(
                name: "MailboxAddress",
                table: "NotificationSources",
                type: "TEXT",
                maxLength: 320,
                nullable: false,
                defaultValue: "");
        }
    }
}
