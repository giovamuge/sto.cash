using MailKit.Search;
using StoCash.Email.Imap;

namespace StoCash.Email.Tests;

public class ServerSearchTests
{
	private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	private static NotificationSource Source(string sender) =>
		NotificationSource.Create(
			Guid.NewGuid(),
			Guid.NewGuid(),
			"Bank",
			sender,
			FilterFormat.Gmail,
			"CODE",
			Now
		);

	/// <summary>Flattens the OR tree into the terms it asks the server for.</summary>
	private static List<string> Terms(SearchQuery query) =>
		query switch
		{
			BinarySearchQuery binary => [.. Terms(binary.Left), .. Terms(binary.Right)],
			TextSearchQuery text => [$"{text.Term}:{text.Text}"],
			_ => [query.Term.ToString()],
		};

	[Fact]
	public void Asks_for_every_sender_plus_the_probe_and_Googles_confirmation()
	{
		var query = ServerSearch.ForSenders([Source("@finecobank.com"), Source("@paypal.it")]);

		var terms = Terms(query!);
		Assert.Contains("SubjectContains:[StoCash-Verify]", terms);
		Assert.Contains("FromContains:forwarding-noreply@google.com", terms);
		Assert.Contains("FromContains:@finecobank.com", terms);
		Assert.Contains("FromContains:@paypal.it", terms);
	}

	[Fact]
	public void Asks_once_for_a_sender_two_accounts_share()
	{
		var query = ServerSearch.ForSenders([Source("@unicredit.it"), Source("@UniCredit.it")]);

		Assert.Single(
			Terms(query!),
			term => term.Contains("unicredit", StringComparison.OrdinalIgnoreCase)
		);
	}

	[Fact]
	public void Leaves_a_very_large_sender_list_to_the_envelope_pass()
	{
		var sources = Enumerable.Range(0, 41).Select(index => Source($"@bank{index}.it")).ToList();

		Assert.Null(ServerSearch.ForSenders(sources));
	}
}
