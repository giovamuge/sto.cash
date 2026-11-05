using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StoCash.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class OneDefaultPayoutAccount : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Owners left with more than one default by a race keep the
            // oldest, so the index below can be created.
            migrationBuilder.Sql(
                """
                UPDATE "PayoutAccounts" SET "IsDefault" = 0
                WHERE "IsDefault" = 1
                  AND "Id" <> (
                    SELECT p."Id" FROM "PayoutAccounts" AS p
                    WHERE p."OwnerUserId" = "PayoutAccounts"."OwnerUserId" AND p."IsDefault" = 1
                    ORDER BY p."CreatedAt", p."Id"
                    LIMIT 1
                  );
                """
            );

            migrationBuilder.CreateIndex(
                name: "IX_PayoutAccounts_OwnerUserId_Default",
                table: "PayoutAccounts",
                column: "OwnerUserId",
                unique: true,
                filter: "\"IsDefault\" = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PayoutAccounts_OwnerUserId_Default",
                table: "PayoutAccounts");
        }
    }
}
