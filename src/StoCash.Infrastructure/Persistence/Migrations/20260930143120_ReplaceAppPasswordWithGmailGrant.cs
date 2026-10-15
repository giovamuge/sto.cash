using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StoCash.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceAppPasswordWithGmailGrant : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // App passwords cannot become OAuth grants. Delete them before the
            // columns are renamed — otherwise an app password's ciphertext would
            // land in ProtectedRefreshToken — and put those mailboxes back to
            // forwarding, disconnected, so their owners are asked to reconnect.
            migrationBuilder.Sql("DELETE FROM MailboxCredentials;");
            migrationBuilder.Sql(
                "UPDATE ConnectedMailboxes SET Method = 0, State = 2 WHERE Method = 1;");

            migrationBuilder.DropColumn(
                name: "Host",
                table: "MailboxCredentials");

            migrationBuilder.DropColumn(
                name: "Port",
                table: "MailboxCredentials");

            migrationBuilder.RenameColumn(
                name: "Username",
                table: "MailboxCredentials",
                newName: "AccountEmail");

            migrationBuilder.RenameColumn(
                name: "UseSsl",
                table: "MailboxCredentials",
                newName: "WatchFrom");

            migrationBuilder.RenameColumn(
                name: "ProtectedPassword",
                table: "MailboxCredentials",
                newName: "ProtectedRefreshToken");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The same in reverse: a Gmail grant is not an app password.
            migrationBuilder.Sql("DELETE FROM MailboxCredentials;");
            migrationBuilder.Sql(
                "UPDATE ConnectedMailboxes SET Method = 0, State = 2 WHERE Method = 1;");

            migrationBuilder.RenameColumn(
                name: "WatchFrom",
                table: "MailboxCredentials",
                newName: "UseSsl");

            migrationBuilder.RenameColumn(
                name: "ProtectedRefreshToken",
                table: "MailboxCredentials",
                newName: "ProtectedPassword");

            migrationBuilder.RenameColumn(
                name: "AccountEmail",
                table: "MailboxCredentials",
                newName: "Username");

            migrationBuilder.AddColumn<string>(
                name: "Host",
                table: "MailboxCredentials",
                type: "TEXT",
                maxLength: 253,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "Port",
                table: "MailboxCredentials",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);
        }
    }
}
