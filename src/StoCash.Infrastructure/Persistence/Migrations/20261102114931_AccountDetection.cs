using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StoCash.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AccountDetection : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "NotificationSourceId",
                table: "PayoutAccounts",
                type: "TEXT",
                nullable: true);

            // The link moves from the source to the account, so it is copied
            // before the old column goes. Then sources that duplicate one
            // (mailbox, sender) are folded into the oldest: their accounts
            // and templates are repointed, and the twins, identical
            // configuration, are dropped before the unique index needs them gone.
            migrationBuilder.Sql(@"
UPDATE PayoutAccounts SET NotificationSourceId = (
    SELECT s.Id FROM NotificationSources s
    WHERE s.PayoutAccountId = PayoutAccounts.Id
    ORDER BY s.CreatedAt, s.Id LIMIT 1);

UPDATE PayoutAccounts SET NotificationSourceId = (
    SELECT k.Id FROM NotificationSources d
    JOIN NotificationSources k
        ON k.ConnectedMailboxId = d.ConnectedMailboxId AND k.SenderPattern = d.SenderPattern
    WHERE d.Id = PayoutAccounts.NotificationSourceId
    ORDER BY k.CreatedAt, k.Id LIMIT 1)
WHERE NotificationSourceId IS NOT NULL;

UPDATE ExtractionTemplates SET NotificationSourceId = (
    SELECT k.Id FROM NotificationSources d
    JOIN NotificationSources k
        ON k.ConnectedMailboxId = d.ConnectedMailboxId AND k.SenderPattern = d.SenderPattern
    WHERE d.Id = ExtractionTemplates.NotificationSourceId
    ORDER BY k.CreatedAt, k.Id LIMIT 1)
WHERE EXISTS (SELECT 1 FROM NotificationSources d WHERE d.Id = ExtractionTemplates.NotificationSourceId);

DELETE FROM NotificationSources WHERE Id <> (
    SELECT k.Id FROM NotificationSources k
    WHERE k.ConnectedMailboxId = NotificationSources.ConnectedMailboxId
        AND k.SenderPattern = NotificationSources.SenderPattern
    ORDER BY k.CreatedAt, k.Id LIMIT 1);
");

            migrationBuilder.DropIndex(
                name: "IX_NotificationSources_PayoutAccountId",
                table: "NotificationSources");

            migrationBuilder.DropIndex(
                name: "IX_NotificationSources_VerificationCode",
                table: "NotificationSources");

            migrationBuilder.DropColumn(
                name: "PayoutAccountId",
                table: "NotificationSources");

            migrationBuilder.DropColumn(
                name: "VerificationCode",
                table: "NotificationSources");

            migrationBuilder.AddColumn<string>(
                name: "ProbeKeywords",
                table: "ConnectedMailboxes",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "VerificationCode",
                table: "ConnectedMailboxes",
                type: "TEXT",
                maxLength: 16,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_PayoutAccounts_NotificationSourceId",
                table: "PayoutAccounts",
                column: "NotificationSourceId");

            migrationBuilder.CreateIndex(
                name: "IX_NotificationSources_ConnectedMailboxId_SenderPattern",
                table: "NotificationSources",
                columns: new[] { "ConnectedMailboxId", "SenderPattern" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ConnectedMailboxes_VerificationCode",
                table: "ConnectedMailboxes",
                column: "VerificationCode",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PayoutAccounts_NotificationSourceId",
                table: "PayoutAccounts");

            migrationBuilder.DropIndex(
                name: "IX_NotificationSources_ConnectedMailboxId_SenderPattern",
                table: "NotificationSources");

            migrationBuilder.DropIndex(
                name: "IX_ConnectedMailboxes_VerificationCode",
                table: "ConnectedMailboxes");

            migrationBuilder.DropColumn(
                name: "NotificationSourceId",
                table: "PayoutAccounts");

            migrationBuilder.DropColumn(
                name: "ProbeKeywords",
                table: "ConnectedMailboxes");

            migrationBuilder.DropColumn(
                name: "VerificationCode",
                table: "ConnectedMailboxes");

            migrationBuilder.AddColumn<Guid>(
                name: "PayoutAccountId",
                table: "NotificationSources",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VerificationCode",
                table: "NotificationSources",
                type: "TEXT",
                maxLength: 16,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_NotificationSources_PayoutAccountId",
                table: "NotificationSources",
                column: "PayoutAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_NotificationSources_VerificationCode",
                table: "NotificationSources",
                column: "VerificationCode",
                unique: true);
        }
    }
}
