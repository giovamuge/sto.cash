namespace StoCash.Domain.Tests;

/// <summary>
/// The link from a source to the payout account it reports on. It is
/// descriptive only — nothing in matching reads it — so the rules here are
/// about it staying absent unless deliberately set.
/// </summary>
public class NotificationSourceAccountLinkTests
{
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	private static NotificationSource CreateSource(Guid? payoutAccountId = null) =>
		NotificationSource.Create(
			Guid.NewGuid(),
			"Fineco",
			"@finecobank.com",
			FilterFormat.Manual,
			"user@gmail.com",
			"VRFYX7K29Q4M",
			Now,
			payoutAccountId: payoutAccountId
		);

	[Fact]
	public void Create_WithoutAccount_LeavesLinkNull()
	{
		Assert.Null(CreateSource().PayoutAccountId);
	}

	[Fact]
	public void Create_WithAccount_KeepsIt()
	{
		var accountId = Guid.NewGuid();

		Assert.Equal(accountId, CreateSource(accountId).PayoutAccountId);
	}

	/// <summary>
	/// An empty Guid is what a caller sends when it means "none" but forgot the
	/// null. Storing it would produce a link pointing at an account that can
	/// never exist, so it reads as unlinked instead.
	/// </summary>
	[Fact]
	public void Create_WithEmptyGuid_LeavesLinkNull()
	{
		Assert.Null(CreateSource(Guid.Empty).PayoutAccountId);
	}

	[Fact]
	public void LinkToPayoutAccount_SetsAndClearsTheLink()
	{
		var source = CreateSource();
		var accountId = Guid.NewGuid();

		source.LinkToPayoutAccount(accountId);
		Assert.Equal(accountId, source.PayoutAccountId);

		source.LinkToPayoutAccount(null);
		Assert.Null(source.PayoutAccountId);
	}

	[Fact]
	public void LinkToPayoutAccount_WithEmptyGuid_ClearsTheLink()
	{
		var source = CreateSource(Guid.NewGuid());

		source.LinkToPayoutAccount(Guid.Empty);

		Assert.Null(source.PayoutAccountId);
	}

	/// <summary>
	/// The link is metadata, not a matching input: a source recognizes its
	/// sender exactly the same whether or not an account is attached.
	/// </summary>
	[Fact]
	public void MatchesSender_IsUnaffectedByTheLink()
	{
		Assert.True(CreateSource().MatchesSender("service@finecobank.com"));
		Assert.True(CreateSource(Guid.NewGuid()).MatchesSender("service@finecobank.com"));
	}
}
