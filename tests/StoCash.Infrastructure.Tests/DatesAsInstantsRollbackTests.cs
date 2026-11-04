using Microsoft.Data.Sqlite;

namespace StoCash.Infrastructure.Tests;

/// <summary>
/// Going back (Down) and the one input Up refuses: a date it cannot read is
/// an error that stops the migration, not a NULL that quietly drops it.
/// </summary>
public sealed class DatesAsInstantsRollbackTests : IDisposable
{
	private readonly MigrationHarness _harness = new();

	[Fact]
	public void Down_writes_text_that_reads_back_as_the_same_instants_and_Up_can_run_again()
	{
		var before = _harness.Before(DatesAsInstantsFixture.Migration);
		_harness.MigrateTo(before);
		DatesAsInstantsFixture.InsertTextRows(_harness);
		_harness.MigrateTo(_harness.Migration(DatesAsInstantsFixture.Migration));

		_harness.MigrateTo(before);

		foreach (
			var (table, column, nullable) in DatesAsInstantsFixture.TextColumns(_harness.Context)
		)
		{
			var texts = nullable ? DatesAsInstantsFixture.Texts : DatesAsInstantsFixture.AllTexts;
			var expected = texts
				.Select(text => DatesAsInstantsFixture.Parse(text).UtcTicks / 1000 * 1000)
				.Order()
				.ToList();

			var stored = _harness.Query(
				$"SELECT typeof(\"{column}\"), \"{column}\" FROM \"{table}\" WHERE \"{column}\" IS NOT NULL",
				row => (Type: row.GetString(0), Text: row.GetString(1))
			);

			Assert.All(stored, row => Assert.Equal("text", row.Type));
			Assert.Equal(
				expected,
				stored
					.Select(row => DatesAsInstantsFixture.Parse(row.Text).UtcTicks)
					.Order()
					.ToList()
			);
		}

		_harness.MigrateTo(_harness.Migration(DatesAsInstantsFixture.Migration));

		var again = _harness.Query(
			"SELECT count(*) FROM \"Payments\" WHERE typeof(\"CreatedAt\") = 'integer'",
			row => row.GetInt64(0)
		);
		Assert.Equal(DatesAsInstantsFixture.AllTexts.Count(), Assert.Single(again));
	}

	[Theory]
	[InlineData("not a date")]
	[InlineData("2026-11-02T12:15:47Z")]
	[InlineData("")]
	public void A_date_in_an_unexpected_shape_stops_the_migration_and_loses_nothing(string text)
	{
		var before = _harness.Before(DatesAsInstantsFixture.Migration);
		_harness.MigrateTo(before);
		_harness.Insert(
			"Payments",
			new Dictionary<string, object?> { ["CreatedAt"] = text, ["PaidAt"] = text }
		);

		Assert.ThrowsAny<Exception>(() =>
			_harness.MigrateTo(_harness.Migration(DatesAsInstantsFixture.Migration))
		);

		var kept = _harness.Query(
			"SELECT \"CreatedAt\", \"PaidAt\" FROM \"Payments\"",
			row => (row.GetString(0), row.GetString(1))
		);
		Assert.Equal((text, text), Assert.Single(kept));
	}

	public void Dispose() => _harness.Dispose();
}
