using StoCash.Email.Gmail;

namespace StoCash.Email.Tests;

/// <summary>
/// What a direct connection asks Google for: each bank's sender AND one of its
/// words, received after the boundary. Nothing else in the inbox is listed.
/// </summary>
public class GmailQueryTests
{
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	private static NotificationSource Source(string pattern, params string[] keywords) =>
		NotificationSource.Create(
			Guid.NewGuid(),
			Guid.NewGuid(),
			"Bank",
			pattern,
			FilterFormat.Gmail,
			"123456",
			Now,
			contentKeywords: keywords
		);

	[Fact]
	public void Each_bank_is_its_sender_and_one_of_its_words_after_the_boundary()
	{
		var query = GmailQuery.For(
			[Source("@finecobank.com", "bonifico", "accredito"), Source("@paypal.it")],
			Now.ToUnixTimeMilliseconds()
		);

		Assert.Equal(
			"((from:@finecobank.com {bonifico accredito}) OR from:@paypal.it) after:1767225600",
			query
		);
	}

	[Fact]
	public void An_account_with_no_bank_asks_for_nothing()
	{
		Assert.Null(GmailQuery.For([], Now.ToUnixTimeMilliseconds()));
	}
}
