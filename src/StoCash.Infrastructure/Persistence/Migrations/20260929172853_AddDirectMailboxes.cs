using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StoCash.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDirectMailboxes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Method",
                table: "ConnectedMailboxes",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "MailboxCredentials",
                columns: table => new
                {
                    MailboxId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Host = table.Column<string>(type: "TEXT", maxLength: 253, nullable: false),
                    Port = table.Column<int>(type: "INTEGER", nullable: false),
                    UseSsl = table.Column<bool>(type: "INTEGER", nullable: false),
                    Username = table.Column<string>(type: "TEXT", maxLength: 254, nullable: false),
                    ProtectedPassword = table.Column<byte[]>(type: "BLOB", nullable: false),
                    ConsecutiveFailures = table.Column<int>(type: "INTEGER", nullable: false),
                    LastError = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    LastPolledAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MailboxCredentials", x => x.MailboxId);
                    table.ForeignKey(
                        name: "FK_MailboxCredentials_ConnectedMailboxes_MailboxId",
                        column: x => x.MailboxId,
                        principalTable: "ConnectedMailboxes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MailboxCredentials");

            migrationBuilder.DropColumn(
                name: "Method",
                table: "ConnectedMailboxes");
        }
    }
}
