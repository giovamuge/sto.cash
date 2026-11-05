using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StoCash.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class DatesAsInstants : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Before the AlterColumns, not after: on SQLite EF rebuilds a table by
            // copying it first, and a statement placed after them would update the
            // tables that are about to be dropped. The integers are written into
            // the still-TEXT columns as digits, which the copy turns into INTEGER.
            foreach (var (table, column) in InstantColumns)
            {
                migrationBuilder.Sql(
                    $"UPDATE \"{table}\" SET \"{column}\" = {TextToInstant($"\"{column}\"")} "
                        + $"WHERE typeof(\"{column}\") = 'text';");
            }

            foreach (var column in InboxColumns)
            {
                migrationBuilder.Sql(
                    $"UPDATE \"InboxEntries\" SET \"{column}\" = {ToUtcInstant($"\"{column}\"")} "
                        + $"WHERE (\"{column}\" & 2047) <> 0;");
            }

            migrationBuilder.AlterColumn<long>(
                name: "UpdatedAt",
                table: "ProfileAvatars",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(DateTimeOffset),
                oldType: "TEXT");

            migrationBuilder.AlterColumn<long>(
                name: "CreatedAt",
                table: "PayoutAccounts",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(DateTimeOffset),
                oldType: "TEXT");

            migrationBuilder.AlterColumn<long>(
                name: "CreatedAt",
                table: "PaymentSchedules",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(DateTimeOffset),
                oldType: "TEXT");

            migrationBuilder.AlterColumn<long>(
                name: "PaidAt",
                table: "Payments",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(DateTimeOffset),
                oldType: "TEXT",
                oldNullable: true);

            migrationBuilder.AlterColumn<long>(
                name: "ExpiresAt",
                table: "Payments",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(DateTimeOffset),
                oldType: "TEXT");

            migrationBuilder.AlterColumn<long>(
                name: "CreatedAt",
                table: "Payments",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(DateTimeOffset),
                oldType: "TEXT");

            migrationBuilder.AlterColumn<long>(
                name: "CallbackNotifiedAt",
                table: "Payments",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(DateTimeOffset),
                oldType: "TEXT",
                oldNullable: true);

            migrationBuilder.AlterColumn<long>(
                name: "SentAt",
                table: "PaymentNotices",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(DateTimeOffset),
                oldType: "TEXT");

            migrationBuilder.AlterColumn<long>(
                name: "OccurredAt",
                table: "PaymentLinkEvents",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(DateTimeOffset),
                oldType: "TEXT");

            migrationBuilder.AlterColumn<long>(
                name: "UpdatedAt",
                table: "PayeeProfiles",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(DateTimeOffset),
                oldType: "TEXT");

            migrationBuilder.AlterColumn<long>(
                name: "LockedUntil",
                table: "PayeeProfiles",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(DateTimeOffset),
                oldType: "TEXT",
                oldNullable: true);

            migrationBuilder.AlterColumn<long>(
                name: "CreatedAt",
                table: "PayeeProfiles",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(DateTimeOffset),
                oldType: "TEXT");

            migrationBuilder.AlterColumn<long>(
                name: "VerifiedAt",
                table: "NotificationSources",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(DateTimeOffset),
                oldType: "TEXT",
                oldNullable: true);

            migrationBuilder.AlterColumn<long>(
                name: "FirstNotificationAt",
                table: "NotificationSources",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(DateTimeOffset),
                oldType: "TEXT",
                oldNullable: true);

            migrationBuilder.AlterColumn<long>(
                name: "CreatedAt",
                table: "NotificationSources",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(DateTimeOffset),
                oldType: "TEXT");

            migrationBuilder.AlterColumn<long>(
                name: "LastPolledAt",
                table: "MailboxCredentials",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(DateTimeOffset),
                oldType: "TEXT",
                oldNullable: true);

            migrationBuilder.AlterColumn<long>(
                name: "UpdatedAt",
                table: "MailboxCheckpoints",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(DateTimeOffset),
                oldType: "TEXT");

            migrationBuilder.AlterColumn<long>(
                name: "CreatedAt",
                table: "ExtractionTemplates",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(DateTimeOffset),
                oldType: "TEXT");

            migrationBuilder.AlterColumn<long>(
                name: "VerifiedAt",
                table: "ConnectedMailboxes",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(DateTimeOffset),
                oldType: "TEXT",
                oldNullable: true);

            migrationBuilder.AlterColumn<long>(
                name: "ForwardingConfirmationAt",
                table: "ConnectedMailboxes",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(DateTimeOffset),
                oldType: "TEXT",
                oldNullable: true);

            migrationBuilder.AlterColumn<long>(
                name: "CreatedAt",
                table: "ConnectedMailboxes",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(DateTimeOffset),
                oldType: "TEXT");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Before the AlterColumns, for the reason given in Up. The inbox's
            // columns were integers before this migration too, so they stay.
            foreach (var (table, column) in InstantColumns)
            {
                migrationBuilder.Sql(
                    $"UPDATE \"{table}\" SET \"{column}\" = {InstantToText($"\"{column}\"")} "
                        + $"WHERE typeof(\"{column}\") = 'integer';");
            }

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "UpdatedAt",
                table: "ProfileAvatars",
                type: "TEXT",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "INTEGER");

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "CreatedAt",
                table: "PayoutAccounts",
                type: "TEXT",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "INTEGER");

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "CreatedAt",
                table: "PaymentSchedules",
                type: "TEXT",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "INTEGER");

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "PaidAt",
                table: "Payments",
                type: "TEXT",
                nullable: true,
                oldClrType: typeof(long),
                oldType: "INTEGER",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "ExpiresAt",
                table: "Payments",
                type: "TEXT",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "INTEGER");

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "CreatedAt",
                table: "Payments",
                type: "TEXT",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "INTEGER");

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "CallbackNotifiedAt",
                table: "Payments",
                type: "TEXT",
                nullable: true,
                oldClrType: typeof(long),
                oldType: "INTEGER",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "SentAt",
                table: "PaymentNotices",
                type: "TEXT",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "INTEGER");

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "OccurredAt",
                table: "PaymentLinkEvents",
                type: "TEXT",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "INTEGER");

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "UpdatedAt",
                table: "PayeeProfiles",
                type: "TEXT",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "INTEGER");

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "LockedUntil",
                table: "PayeeProfiles",
                type: "TEXT",
                nullable: true,
                oldClrType: typeof(long),
                oldType: "INTEGER",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "CreatedAt",
                table: "PayeeProfiles",
                type: "TEXT",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "INTEGER");

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "VerifiedAt",
                table: "NotificationSources",
                type: "TEXT",
                nullable: true,
                oldClrType: typeof(long),
                oldType: "INTEGER",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "FirstNotificationAt",
                table: "NotificationSources",
                type: "TEXT",
                nullable: true,
                oldClrType: typeof(long),
                oldType: "INTEGER",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "CreatedAt",
                table: "NotificationSources",
                type: "TEXT",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "INTEGER");

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "LastPolledAt",
                table: "MailboxCredentials",
                type: "TEXT",
                nullable: true,
                oldClrType: typeof(long),
                oldType: "INTEGER",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "UpdatedAt",
                table: "MailboxCheckpoints",
                type: "TEXT",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "INTEGER");

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "CreatedAt",
                table: "ExtractionTemplates",
                type: "TEXT",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "INTEGER");

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "VerifiedAt",
                table: "ConnectedMailboxes",
                type: "TEXT",
                nullable: true,
                oldClrType: typeof(long),
                oldType: "INTEGER",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "ForwardingConfirmationAt",
                table: "ConnectedMailboxes",
                type: "TEXT",
                nullable: true,
                oldClrType: typeof(long),
                oldType: "INTEGER",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "CreatedAt",
                table: "ConnectedMailboxes",
                type: "TEXT",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "INTEGER");
        }
        // Every DateTimeOffset column of the EF model except the inbox's, which
        // were integers already. The test that runs this migration checks the
        // list against the model, so a column left out fails there.
        private static readonly (string Table, string Column)[] InstantColumns =
        [
            ("ProfileAvatars", "UpdatedAt"),
            ("PayoutAccounts", "CreatedAt"),
            ("PaymentSchedules", "CreatedAt"),
            ("Payments", "PaidAt"),
            ("Payments", "ExpiresAt"),
            ("Payments", "CreatedAt"),
            ("Payments", "CallbackNotifiedAt"),
            ("PaymentNotices", "SentAt"),
            ("PaymentLinkEvents", "OccurredAt"),
            ("PayeeProfiles", "UpdatedAt"),
            ("PayeeProfiles", "LockedUntil"),
            ("PayeeProfiles", "CreatedAt"),
            ("NotificationSources", "VerifiedAt"),
            ("NotificationSources", "FirstNotificationAt"),
            ("NotificationSources", "CreatedAt"),
            ("MailboxCredentials", "LastPolledAt"),
            ("MailboxCheckpoints", "UpdatedAt"),
            ("ExtractionTemplates", "CreatedAt"),
            ("ConnectedMailboxes", "VerifiedAt"),
            ("ConnectedMailboxes", "ForwardingConfirmationAt"),
            ("ConnectedMailboxes", "CreatedAt"),
        ];

        private static readonly string[] InboxColumns = ["ReceivedAt", "ExpiresAt", "BodyExpiresAt"];

        // The stored integer is (UTC ticks / 1000) << 11, the layout of EF's
        // DateTimeOffsetToBinaryConverter with the offset bits left at zero
        // (UtcInstantConverter). 62135596800 is the seconds from 0001-01-01 to
        // the Unix epoch; a tick is 100 ns.
        //
        // EF writes a DateTimeOffset as 'yyyy-MM-dd HH:mm:ss[.fffffff]+HH:mm'.
        // The date and offset go through strftime (which applies the offset and
        // returns whole seconds); the fraction is read from the text and kept
        // out of strftime's way, so the result does not depend on how a given
        // SQLite version treats 59.9996. A text of any other shape yields NULL,
        // which abs() turns into an error that stops the migration: a date is
        // never silently dropped.
        private static string TextToInstant(string text) =>
            "COALESCE((("
            + $"(CAST(strftime('%s', substr({text}, 1, 19) || substr({text}, -6)) AS INTEGER) + 62135596800)"
            + " * 10000000"
            + $" + CASE WHEN substr({text}, 20, 1) = '.' THEN CAST(substr(substr({text}, 21, length({text}) - 26) || '000000', 1, 7) AS INTEGER) ELSE 0 END"
            + ") / 1000) << 11, abs(-9223372036854775808))";

        // The reverse, in the same shape EF writes (a trailing zero of the
        // fraction is dropped, and no fraction at all when it is zero).
        private static string InstantToText(string instant) =>
            $"strftime('%Y-%m-%d %H:%M:%S', (({instant} >> 11) * 1000) / 10000000 - 62135596800, 'unixepoch')"
            + $" || CASE WHEN ((({instant} >> 11) * 1000) % 10000000) = 0 THEN '' ELSE '.' || rtrim(printf('%07d', (({instant} >> 11) * 1000) % 10000000), '0') END"
            + " || '+00:00'";

        // An integer written by EF's own converter carries the offset in its low
        // 11 bits and the local clock above them. Re-expressed as the UTC instant
        // (local - offset, in units of 1000 ticks; a minute is 600000 of them).
        private static string ToUtcInstant(string stored) =>
            $"((({stored} >> 11) - (CASE WHEN ({stored} & 1024) <> 0 THEN ({stored} & 2047) - 2048 ELSE ({stored} & 2047) END) * 600000) << 11)";
    }
}
