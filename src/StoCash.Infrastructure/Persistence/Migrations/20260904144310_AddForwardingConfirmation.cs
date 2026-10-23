using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StoCash.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddForwardingConfirmation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ForwardingConfirmationAt",
                table: "ConnectedMailboxes",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ForwardingConfirmationCode",
                table: "ConnectedMailboxes",
                type: "TEXT",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ForwardingConfirmationUrl",
                table: "ConnectedMailboxes",
                type: "TEXT",
                maxLength: 1024,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ForwardingConfirmationAt",
                table: "ConnectedMailboxes");

            migrationBuilder.DropColumn(
                name: "ForwardingConfirmationCode",
                table: "ConnectedMailboxes");

            migrationBuilder.DropColumn(
                name: "ForwardingConfirmationUrl",
                table: "ConnectedMailboxes");
        }
    }
}
