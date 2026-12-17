using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StoCash.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SettlementEvidence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Evidence",
                table: "Payments",
                type: "INTEGER",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Evidence",
                table: "Payments");
        }
    }
}
