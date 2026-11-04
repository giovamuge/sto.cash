using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StoCash.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class PagingIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PaymentSchedules_OwnerUserId",
                table: "PaymentSchedules");

            migrationBuilder.DropIndex(
                name: "IX_Payments_ScheduleId",
                table: "Payments");

            migrationBuilder.DropIndex(
                name: "IX_PaymentLinkEvents_PaymentId",
                table: "PaymentLinkEvents");

            migrationBuilder.DropIndex(
                name: "IX_InboxEntries_OwnerUserId_ConnectedMailboxId",
                table: "InboxEntries");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentSchedules_OwnerUserId_CreatedAt_Id",
                table: "PaymentSchedules",
                columns: new[] { "OwnerUserId", "CreatedAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_Payments_OwnerUserId_CreatedAt_Id",
                table: "Payments",
                columns: new[] { "OwnerUserId", "CreatedAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_Payments_ScheduleId_DueDate_Id",
                table: "Payments",
                columns: new[] { "ScheduleId", "DueDate", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_PaymentLinkEvents_PaymentId_OccurredAt_Id",
                table: "PaymentLinkEvents",
                columns: new[] { "PaymentId", "OccurredAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_InboxEntries_OwnerUserId_ConnectedMailboxId_ReceivedAt_Id",
                table: "InboxEntries",
                columns: new[] { "OwnerUserId", "ConnectedMailboxId", "ReceivedAt", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PaymentSchedules_OwnerUserId_CreatedAt_Id",
                table: "PaymentSchedules");

            migrationBuilder.DropIndex(
                name: "IX_Payments_OwnerUserId_CreatedAt_Id",
                table: "Payments");

            migrationBuilder.DropIndex(
                name: "IX_Payments_ScheduleId_DueDate_Id",
                table: "Payments");

            migrationBuilder.DropIndex(
                name: "IX_PaymentLinkEvents_PaymentId_OccurredAt_Id",
                table: "PaymentLinkEvents");

            migrationBuilder.DropIndex(
                name: "IX_InboxEntries_OwnerUserId_ConnectedMailboxId_ReceivedAt_Id",
                table: "InboxEntries");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentSchedules_OwnerUserId",
                table: "PaymentSchedules",
                column: "OwnerUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Payments_ScheduleId",
                table: "Payments",
                column: "ScheduleId");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentLinkEvents_PaymentId",
                table: "PaymentLinkEvents",
                column: "PaymentId");

            migrationBuilder.CreateIndex(
                name: "IX_InboxEntries_OwnerUserId_ConnectedMailboxId",
                table: "InboxEntries",
                columns: new[] { "OwnerUserId", "ConnectedMailboxId" });
        }
    }
}
