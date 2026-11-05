using Microsoft.EntityFrameworkCore;

namespace StoCash.Application.Tests;

/// <summary>
/// What the collection run costs the database: it reads the payments being
/// chased without tracking them, and writes the notices it sent together —
/// without losing the ones already sent if the run is stopped halfway.
/// </summary>
public class CollectionJobCostTests
{
	private static Task<Payment> RequestAsync(CollectionFixture fixture, string payer) =>
		fixture.Payments.CreateAsync(
			fixture.Owner,
			50m,
			"EUR",
			description: "Cena",
			payerName: payer,
			collection: new PaymentCollection(new DateOnly(2026, 3, 10), $"{payer}@example.com")
		);

	[Fact]
	public async Task The_payments_being_chased_are_not_tracked()
	{
		await using var fixture = await CollectionFixture.CreateAsync();
		await RequestAsync(fixture, "luca");
		fixture.Context.ChangeTracker.Clear();

		await fixture.Runner.RunOnceAsync();

		Assert.Empty(fixture.Context.ChangeTracker.Entries<Payment>());
	}

	[Fact]
	public async Task The_notices_of_a_run_are_saved_together_not_one_save_each()
	{
		await using var fixture = await CollectionFixture.CreateAsync();
		await RequestAsync(fixture, "luca");
		await RequestAsync(fixture, "marta");
		await RequestAsync(fixture, "paolo");
		var before = fixture.Saves.Saves;

		await fixture.Runner.RunOnceAsync();

		Assert.Equal(3, fixture.Mail.SentMessages.Count);
		Assert.Equal(before + 1, fixture.Saves.Saves);
		Assert.Equal(3, await fixture.Context.PaymentNotices.CountAsync());
	}

	[Fact]
	public async Task A_run_stopped_halfway_still_records_what_it_sent_so_nothing_is_sent_twice()
	{
		await using var fixture = await CollectionFixture.CreateAsync();
		await RequestAsync(fixture, "luca");
		await RequestAsync(fixture, "marta");
		fixture.Mail.CancelAfter = 1;

		await Assert.ThrowsAsync<OperationCanceledException>(() => fixture.Runner.RunOnceAsync());

		Assert.Single(fixture.Mail.SentMessages);
		Assert.Equal(1, await fixture.Context.PaymentNotices.CountAsync());

		fixture.Mail.CancelAfter = null;
		await fixture.Runner.RunOnceAsync();

		// The second request is sent now; the first is not sent again.
		Assert.Equal(2, fixture.Mail.SentMessages.Count);
		Assert.Equal(2, fixture.Mail.SentMessages.Select(message => message.To).Distinct().Count());
	}
}
