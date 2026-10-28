namespace StoCash.Domain.Tests;

public class InboxEntryTests
{
	private static readonly DateTimeOffset Now = new(2026, 10, 28, 9, 0, 0, TimeSpan.Zero);

	[Fact]
	public void A_bank_notification_can_never_keep_its_body()
	{
		var entry = Entry();
		entry.Classify(InboxEntryKind.Notification, "Matched", Guid.NewGuid());

		Assert.False(entry.TryKeepBody("Importo 42,50 EUR da Mario Rossi", Now.AddDays(7)));
		Assert.Null(entry.Body);
	}

	[Fact]
	public void Reclassifying_a_provider_message_drops_the_body_it_kept()
	{
		var entry = Entry();
		entry.Classify(InboxEntryKind.ProviderMessage);
		entry.TryKeepBody("Confirm forwarding", Now.AddDays(7));

		entry.Classify(InboxEntryKind.Unreadable);

		Assert.Null(entry.Body);
		Assert.Null(entry.BodyExpiresAt);
	}

	[Fact]
	public void A_body_never_outlives_its_entry()
	{
		var entry = Entry(expiresAt: Now.AddDays(3));
		entry.Classify(InboxEntryKind.ProviderMessage);

		entry.TryKeepBody("Confirm forwarding", Now.AddDays(7));

		Assert.Equal(Now.AddDays(3), entry.BodyExpiresAt);
	}

	/// <summary>Whoever can mail the address chooses these: every one is capped.</summary>
	[Fact]
	public void Hostile_lengths_are_cut_to_the_column_sizes()
	{
		var entry = InboxEntry.Record(
			Guid.NewGuid(),
			Guid.NewGuid(),
			"key",
			new string('f', 10_000),
			new string('s', 10_000),
			Now,
			Now.AddDays(30)
		);
		entry.Classify(InboxEntryKind.ProviderMessage, new string('o', 500));
		entry.TryKeepBody(new string('b', 1_000_000), Now.AddDays(7));

		Assert.Equal(InboxEntry.MaxFromLength, entry.From.Length);
		Assert.Equal(InboxEntry.MaxSubjectLength, entry.Subject!.Length);
		Assert.Equal(InboxEntry.MaxOutcomeLength, entry.Outcome!.Length);
		Assert.Equal(InboxEntry.MaxBodyLength, entry.Body!.Length);
	}

	private static InboxEntry Entry(DateTimeOffset? expiresAt = null) =>
		InboxEntry.Record(
			Guid.NewGuid(),
			Guid.NewGuid(),
			"key",
			"noreply@bank.example",
			"Bonifico",
			Now,
			expiresAt ?? Now.AddDays(30)
		);
}
