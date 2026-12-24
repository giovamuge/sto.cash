using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using StoCash.Domain.Banking;
using StoCash.Domain.Codes;
using StoCash.Domain.Mailboxes;
using StoCash.Domain.Plans;

namespace StoCash.Infrastructure.Tests;

/// <summary>
/// The dates EF Core wrote as text before the DatesAsInstants migration, in
/// the shapes it writes them: with and without a fraction, with the offset the
/// value carried, and at the edges that tripped a naive conversion (a fraction
/// that rounds up into the next second, the default date, the largest).
/// </summary>
internal static class DatesAsInstantsFixture
{
	public const string Migration = "_DatesAsInstants";

	public static readonly string[] Texts =
	[
		"2026-11-02 12:15:47.412438+00:00",
		"2026-11-02 12:15:47+00:00",
		"2026-11-02 14:15:47.4124380+02:00",
		"2026-11-02 06:45:47.9999999-05:30",
		"2026-12-31 23:59:59.9996+00:00",
		"2026-03-29 02:30:00.1+01:00",
		"2026-11-02 02:15:47.0000001+14:00",
		"0001-01-01 00:00:00+00:00",
		"9999-12-31 23:59:59.9999999+00:00",
	];

	/// <summary>The payment holding <c>Texts[index]</c>, so one row can be looked at alone.</summary>
	public static Guid PaymentId(int index) => new(index + 1, 0, 0, new byte[8]);

	/// <summary>The date of the row that leaves every nullable date column NULL.</summary>
	public const string SentinelText = "2026-06-15 08:00:00+00:00";

	public static IEnumerable<string> AllTexts => Texts.Append(SentinelText);

	public static DateTimeOffset Parse(string text) =>
		DateTimeOffset.Parse(text, CultureInfo.InvariantCulture);

	/// <summary>
	/// Every date column of the EF model that was TEXT before: all but the
	/// inbox's, those of tables created after the migration
	/// (<see cref="TablesAddedLater"/>), and columns added after it
	/// (<see cref="AddedLater"/>).
	/// </summary>
	private static readonly HashSet<string> AddedLater = ["CallbackQueuedAt"];

	private static readonly HashSet<Type> TablesAddedLater =
	[
		typeof(InboxEntry),
		typeof(PaymentCode),
		typeof(BankConnection),
		typeof(BankAuthorization),
		typeof(Subscription),
	];

	public static List<(string Table, string Column, bool Nullable)> TextColumns(
		StoCashDbContext context
	) =>
		context
			.Model.GetEntityTypes()
			.Where(entity => !TablesAddedLater.Contains(entity.ClrType))
			.SelectMany(entity =>
				entity
					.GetProperties()
					.Where(property =>
						(
							property.ClrType == typeof(DateTimeOffset)
							|| property.ClrType == typeof(DateTimeOffset?)
						) && !AddedLater.Contains(property.GetColumnName())
					)
					.Select(property =>
						(entity.GetTableName()!, property.GetColumnName(), property.IsNullable)
					)
			)
			.ToList();

	/// <summary>
	/// One row per text, all of a table's date columns holding that text, and
	/// one more whose nullable date columns are NULL.
	/// </summary>
	public static void InsertTextRows(MigrationHarness harness)
	{
		foreach (var table in TextColumns(harness.Context).GroupBy(column => column.Table))
		{
			for (var index = 0; index <= Texts.Length; index++)
			{
				var sentinel = index == Texts.Length;
				var text = sentinel ? SentinelText : Texts[index];
				var values = table
					.Where(column => !(sentinel && column.Nullable))
					.ToDictionary(column => column.Column, column => (object?)text);
				if (table.Key == "Payments")
				{
					values["Id"] = PaymentId(index).ToString();
					values["Amount"] = "25.00";
					values["Currency"] = "EUR";
				}

				harness.Insert(table.Key, values);
			}
		}
	}

	/// <summary>
	/// Inbox rows as the built-in converter wrote them: the local clock above,
	/// the offset in the low bits.
	/// </summary>
	public static void InsertInboxRows(MigrationHarness harness)
	{
		var builtIn = new DateTimeOffsetToBinaryConverter();
		foreach (var offset in InboxOffsets)
		{
			var moment = InboxMoment.ToOffset(TimeSpan.FromMinutes(offset));
			var stored = (long)builtIn.ConvertToProvider(moment)!;
			harness.Insert(
				"InboxEntries",
				new Dictionary<string, object?>
				{
					["ReceivedAt"] = stored,
					["ExpiresAt"] = stored,
					["BodyExpiresAt"] = stored,
				}
			);
		}
	}

	public static readonly int[] InboxOffsets = [0, 120, -330, 345];

	public static readonly DateTimeOffset InboxMoment = new(2026, 11, 2, 12, 15, 47, TimeSpan.Zero);
}
