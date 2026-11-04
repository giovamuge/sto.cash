using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace StoCash.Infrastructure.Tests;

/// <summary>
/// The DatesAsInstants migration on the rows EF Core wrote as text: every
/// date column becomes the integer the model now reads, for the same instant.
/// </summary>
public sealed class DatesAsInstantsMigrationTests : IDisposable
{
	private readonly MigrationHarness _harness = new();
	private readonly UtcInstantConverter _converter = new();

	public DatesAsInstantsMigrationTests()
	{
		_harness.MigrateTo(_harness.Before(DatesAsInstantsFixture.Migration));
		DatesAsInstantsFixture.InsertTextRows(_harness);
		DatesAsInstantsFixture.InsertInboxRows(_harness);
		_harness.MigrateTo(_harness.Migration(DatesAsInstantsFixture.Migration));
	}

	[Fact]
	public void Every_date_column_holds_the_integer_the_model_writes_for_that_instant()
	{
		foreach (
			var (table, column, nullable) in DatesAsInstantsFixture.TextColumns(_harness.Context)
		)
		{
			var texts = nullable ? DatesAsInstantsFixture.Texts : DatesAsInstantsFixture.AllTexts;
			var expected = texts
				.Select(text =>
					(long)_converter.ConvertToProvider(DatesAsInstantsFixture.Parse(text))!
				)
				.Order()
				.ToList();

			var stored = _harness.Query(
				$"SELECT typeof(\"{column}\"), \"{column}\" FROM \"{table}\" WHERE \"{column}\" IS NOT NULL ORDER BY 2",
				row => (Type: row.GetString(0), Value: row.GetInt64(1))
			);

			Assert.All(stored, row => Assert.Equal("integer", row.Type));
			Assert.Equal(expected, stored.Select(row => row.Value).ToList());
		}
	}

	[Fact]
	public void A_nullable_date_that_was_NULL_stays_NULL()
	{
		foreach (
			var (table, column, _) in DatesAsInstantsFixture
				.TextColumns(_harness.Context)
				.Where(c => c.Nullable)
		)
		{
			var nulls = _harness.Query(
				$"SELECT count(*) FROM \"{table}\" WHERE \"{column}\" IS NULL",
				row => row.GetInt64(0)
			);

			Assert.Equal(1, Assert.Single(nulls));
		}
	}

	[Fact]
	public void A_date_in_UTC_is_exactly_the_integer_EFs_own_converter_writes()
	{
		var builtIn = new DateTimeOffsetToBinaryConverter();

		for (var index = 0; index < DatesAsInstantsFixture.Texts.Length; index++)
		{
			var instant = DatesAsInstantsFixture.Parse(DatesAsInstantsFixture.Texts[index]);
			if (instant.Offset != TimeSpan.Zero)
			{
				continue;
			}

			var stored = _harness.Query(
				$"SELECT \"CreatedAt\" FROM \"Payments\" WHERE \"Id\" = '{DatesAsInstantsFixture.PaymentId(index)}'",
				row => row.GetInt64(0)
			);

			Assert.Equal((long)builtIn.ConvertToProvider(instant)!, Assert.Single(stored));
		}
	}

	[Fact]
	public async Task The_payments_read_back_through_EF_at_the_same_instants()
	{
		_harness.MigrateToLatest();
		var payments = await _harness
			.Context.Payments.AsNoTracking()
			.OrderBy(payment => payment.CreatedAt)
			.ToListAsync();

		var expected = DatesAsInstantsFixture
			.AllTexts.Select(DatesAsInstantsFixture.Parse)
			.Select(instant => instant.UtcTicks / 1000 * 1000)
			.Order()
			.ToList();

		Assert.Equal(expected, payments.Select(payment => payment.CreatedAt.UtcTicks).ToList());
		Assert.Equal(
			expected,
			payments.Select(payment => payment.ExpiresAt.UtcTicks).Order().ToList()
		);
		Assert.Equal(1, payments.Count(payment => payment.PaidAt is null));
	}

	[Fact]
	public void The_inbox_dates_written_with_an_offset_become_the_instant_in_UTC()
	{
		var expected = (long)_converter.ConvertToProvider(DatesAsInstantsFixture.InboxMoment)!;

		var stored = _harness.Query(
			"SELECT \"ReceivedAt\", \"ExpiresAt\", \"BodyExpiresAt\" FROM \"InboxEntries\"",
			row => (row.GetInt64(0), row.GetInt64(1), row.GetInt64(2))
		);

		Assert.Equal(DatesAsInstantsFixture.InboxOffsets.Length, stored.Count);
		Assert.All(stored, row => Assert.Equal((expected, expected, expected), row));
	}

	public void Dispose() => _harness.Dispose();
}
