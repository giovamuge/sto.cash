using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StoCash.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class PaymentEvents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CallbackEvent",
                table: "Payments",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "CallbackQueuedAt",
                table: "Payments",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CallbackSequence",
                table: "Payments",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            // A callback owed before events existed was a paid one: keep it owed.
            migrationBuilder.Sql(
                "UPDATE \"Payments\" SET \"CallbackEvent\" = 1, \"CallbackSequence\" = 1, "
                + "\"CallbackQueuedAt\" = \"PaidAt\" WHERE \"CallbackAttemptsLeft\" > 0;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CallbackEvent",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "CallbackQueuedAt",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "CallbackSequence",
                table: "Payments");
        }
    }
}
