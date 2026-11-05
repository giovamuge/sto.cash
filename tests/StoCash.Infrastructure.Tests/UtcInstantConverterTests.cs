using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using StoCash.Domain.Payouts;

namespace StoCash.Infrastructure.Tests;

/// <summary>
/// Dates are stored as integers SQLite can compare and sort, so that date
/// filters and orderings run in the database instead of after loading every
/// row. EF's own DateTimeOffset-to-long converter packs the local clock, which
/// orders by wall time rather than by instant when offsets differ; this one
/// stores the instant.
/// </summary>
public sealed class UtcInstantConverterTests : IDisposable
{
	private static readonly DateTimeOffset Noon = new(2026, 11, 2, 12, 15, 47, TimeSpan.Zero);

	private readonly SqliteTestDatabase _database = new();

	[Fact]
	public void Every_date_column_of_the_model_is_stored_as_an_integer()
	{
		var text = _database
			.Context.Model.GetEntityTypes()
			.SelectMany(entity =>
				entity
					.GetProperties()
					.Where(property =>
						property.ClrType == typeof(DateTimeOffset)
						|| property.ClrType == typeof(DateTimeOffset?)
					)
					.Where(property => property.GetColumnType() != "INTEGER")
					.Select(property => $"{entity.ClrType.Name}.{property.Name}")
			)
			.ToList();

		Assert.Empty(text);
	}

	[Fact]
	public async Task Instants_sort_by_when_they_happened_not_by_the_clock_they_were_written_on()
	{
		// 13:00+02:00 is 11:00 UTC, earlier than 12:00Z although its clock reads later.
		var local = new DateTimeOffset(2026, 11, 2, 13, 0, 0, TimeSpan.FromHours(2));
		var utc = new DateTimeOffset(2026, 11, 2, 12, 0, 0, TimeSpan.Zero);
		var west = new DateTimeOffset(2026, 11, 2, 5, 0, 0, TimeSpan.FromHours(-8)); // 13:00Z

		foreach (var createdAt in new[] { west, utc, local })
		{
			_database.Context.PayoutAccounts.Add(Account(createdAt));
		}

		await _database.Context.SaveChangesAsync();

		var ordered = await _database
			.Context.PayoutAccounts.AsNoTracking()
			.OrderBy(account => account.CreatedAt)
			.Select(account => account.CreatedAt)
			.ToListAsync();

		Assert.Equal([local, utc, west], ordered);
	}

	[Fact]
	public async Task A_comparison_in_SQL_judges_the_instant_whatever_offset_the_bound_value_has()
	{
		_database.Context.PayoutAccounts.Add(Account(Noon));
		await _database.Context.SaveChangesAsync();

		// 14:15:47+02:00 is the same instant as Noon.
		var sameInstant = new DateTimeOffset(2026, 11, 2, 14, 15, 47, TimeSpan.FromHours(2));

		var atOrBefore = await _database.Context.PayoutAccounts.CountAsync(account =>
			account.CreatedAt <= sameInstant
		);
		var strictlyBefore = await _database.Context.PayoutAccounts.CountAsync(account =>
			account.CreatedAt < sameInstant
		);

		Assert.Equal(1, atOrBefore);
		Assert.Equal(0, strictlyBefore);
	}

	[Fact]
	public async Task A_stored_date_reads_back_as_the_same_instant_to_a_tenth_of_a_millisecond()
	{
		var written = new DateTimeOffset(2026, 11, 2, 12, 15, 47, TimeSpan.FromHours(1)).AddTicks(
			4_124_380
		);
		_database.Context.PayoutAccounts.Add(Account(written));
		await _database.Context.SaveChangesAsync();

		var stored = await _database
			.Context.PayoutAccounts.AsNoTracking()
			.Select(account => account.CreatedAt)
			.SingleAsync();

		Assert.Equal(written.UtcTicks / 1000 * 1000, stored.UtcTicks);
	}

	[Fact]
	public void It_reads_what_the_built_in_converter_wrote_including_its_offset()
	{
		var builtIn = new DateTimeOffsetToBinaryConverter();
		var converter = new UtcInstantConverter();

		foreach (var offset in new[] { 0, 60, -330, 345, 840, -720 })
		{
			var written = new DateTimeOffset(2026, 11, 2, 12, 15, 47, TimeSpan.FromMinutes(offset));
			var stored = (long)builtIn.ConvertToProvider(written)!;

			var read = (DateTimeOffset)converter.ConvertFromProvider(stored)!;

			Assert.Equal(written.UtcTicks, read.UtcTicks);
		}
	}

	[Fact]
	public void It_writes_a_value_the_built_in_converter_reads_back_as_the_same_instant()
	{
		var builtIn = new DateTimeOffsetToBinaryConverter();
		var converter = new UtcInstantConverter();
		var written = new DateTimeOffset(2026, 11, 2, 12, 15, 47, TimeSpan.FromMinutes(-330));

		var stored = (long)converter.ConvertToProvider(written)!;
		var read = (DateTimeOffset)builtIn.ConvertFromProvider(stored)!;

		Assert.Equal(written.UtcTicks, read.UtcTicks);
	}

	private static PayoutAccount Account(DateTimeOffset createdAt) =>
		PayoutAccount.Create(
			Guid.NewGuid(),
			"Conto",
			createdAt,
			new PayoutDetails(PayPalHandle: "anna"),
			isDefault: true
		);

	public void Dispose() => _database.Dispose();
}
