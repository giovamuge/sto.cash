using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StoCash.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CallbackDelivery : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CallbackAttemptsLeft",
                table: "Payments",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_Payments_CallbackAttemptsLeft",
                table: "Payments",
                column: "CallbackAttemptsLeft",
                filter: "\"CallbackAttemptsLeft\" > 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Payments_CallbackAttemptsLeft",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "CallbackAttemptsLeft",
                table: "Payments");
        }
    }
}
