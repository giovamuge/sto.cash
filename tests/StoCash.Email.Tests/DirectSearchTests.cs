using MailKit.Search;
using StoCash.Email.Direct;

namespace StoCash.Email.Tests;

public class DirectSearchTests
{
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	private static NotificationSource Source(string sender, params string[] keywords) =>
		NotificationSource.Create(
			Guid.NewGuid(),
			Guid.NewGuid(),
			"Bank",
			sender,
			FilterFormat.Manual,
			"CODE",
			Now,
			keywords
		);

	[Fact]
	public void Nothing_to_look_for_without_a_bank() => Assert.Null(DirectSearch.For([]));

	[Fact]
	public void Asks_for_the_sender_and_any_of_its_words()
	{
		var query = DirectSearch.For([Source("@finecobank.com", "bonifico", "accredito")]);

		var and = Assert.IsType<BinarySearchQuery>(query);
		Assert.Equal(SearchTerm.And, and.Term);
		Assert.Equal("@finecobank.com", Assert.IsType<TextSearchQuery>(and.Left).Text);

		var words = Assert.IsType<BinarySearchQuery>(and.Right);
		Assert.Equal(SearchTerm.Or, words.Term);
		Assert.Equal(
			["bonifico", "accredito"],
			new[] { words.Left, words.Right }.Select(term =>
				Assert.IsType<TextSearchQuery>(term).Text
			)
		);
	}

	[Fact]
	public void Keeps_each_banks_words_with_its_own_sender()
	{
		var query = DirectSearch.For([Source("@fineco.it", "bonifico"), Source("@paypal.it")]);

		var or = Assert.IsType<BinarySearchQuery>(query);
		Assert.Equal(SearchTerm.Or, or.Term);
		Assert.Equal(SearchTerm.And, or.Left.Term);
		Assert.Equal("@paypal.it", Assert.IsType<TextSearchQuery>(or.Right).Text);
	}
}
