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
			Guid.NewGuid(),
			"Intesa Sanpaolo",
			"@intesasanpaolo.it",
			format,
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
				Guid.NewGuid(),
				displayName,
				"@bank.example",
				FilterFormat.Gmail,
				"VRFYX7K29Q4M",
				Now
			)
		);
	}

	/// <summary>
	/// A source with no connected mailbox has no ingest address, so nothing
	/// arriving could ever be attributed to it.
	/// </summary>
	[Fact]
	public void Create_RejectsAnEmptyConnectedMailbox()
	{
		Assert.Throws<ArgumentException>(() =>
			NotificationSource.Create(
				Guid.NewGuid(),
				Guid.Empty,
				"Intesa Sanpaolo",
				"@bank.example",
				FilterFormat.Gmail,
				"VRFYX7K29Q4M",
				Now
			)
		);
	}

	/// <summary>
	/// The owner is what scopes source matching to one customer's own sources,
	/// so a source without one could never be searched safely.
	/// </summary>
	[Fact]
	public void Create_RejectsAnEmptyOwner()
	{
		Assert.Throws<ArgumentException>(() =>
			NotificationSource.Create(
				Guid.Empty,
				Guid.NewGuid(),
				"TestBank",
				"@testbank.example",
				FilterFormat.Gmail,
				"VRFYX7K29Q4M",
				new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
			)
		);
	}
}
