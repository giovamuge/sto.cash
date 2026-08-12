namespace StoCash.Domain.Tests;

public class NotificationSourceValidationTests
{
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	private static NotificationSource CreateSource(
		FilterFormat format = FilterFormat.Gmail,
		IReadOnlyList<string>? contentKeywords = null
	) =>
		NotificationSource.Create(
			Guid.NewGuid(),
			"Intesa Sanpaolo",
			"@intesasanpaolo.it",
			format,
			"user@gmail.com",
			"VRFYX7K29Q4M",
			Now,
			contentKeywords
		);

	[Theory]
	[InlineData("")]
	[InlineData("   ")]
	public void Create_RejectsEmptyDisplayName(string displayName)
	{
		Assert.Throws<ArgumentException>(() =>
			NotificationSource.Create(
				Guid.NewGuid(),
				displayName,
				"@bank.example",
				FilterFormat.Gmail,
				"user@gmail.com",
				"VRFYX7K29Q4M",
				Now
			)
		);
	}

	[Theory]
	[InlineData("")]
	[InlineData("   ")]
	public void Create_RejectsEmptyMailboxAddress(string mailboxAddress)
	{
		Assert.Throws<ArgumentException>(() =>
			NotificationSource.Create(
				Guid.NewGuid(),
				"Intesa Sanpaolo",
				"@bank.example",
				FilterFormat.Gmail,
				mailboxAddress,
				"VRFYX7K29Q4M",
				Now
			)
		);
	}

	/// <summary>
	/// The owner is how an incoming message is attributed to a customer: the
	/// ingestion mailbox is shared, so a source without one could never say
	/// whose notification just arrived.
	/// </summary>
	[Fact]
	public void Create_RejectsAnEmptyOwner()
	{
		Assert.Throws<ArgumentException>(() =>
			NotificationSource.Create(
				Guid.Empty,
				"TestBank",
				"@testbank.example",
				FilterFormat.Gmail,
				"user@gmail.com",
				"VRFYX7K29Q4M",
				new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
			)
		);
	}
}
