using StoCash.Domain.Mailboxes;
using StoCash.Email.Ingestion;

namespace StoCash.Email.Tests;

/// <summary>
/// What a message leaves in its owner's sto.cash inbox. The privacy rule is the
/// point: a provider message keeps its body because the owner needs its link,
/// and a bank notification never does — its amounts and names stay only in the
/// payment it settled.
/// </summary>
public class EmailIngestionPipelineInboxTests : IDisposable
{
	private static readonly Guid Anna = Guid.NewGuid();
	private static readonly Guid Marco = Guid.NewGuid();

	private readonly IngestionPipelineFixture _fixture = new();

	[Fact]
	public async Task A_settled_notification_shows_its_outcome_but_keeps_no_body()
	{
		var anna = await _fixture.ConnectAsync(Anna, "anna@gmail.com");
		var payment = await _fixture.Payments.CreateAsync(Anna, 42.50m, "EUR");

		await _fixture.ProcessAsync(
			$"Importo: 42,50 EUR\nCausale: {payment.Token}\nIBAN IT60X0542811101000000123456",
			_fixture.IngestAddressOf(anna)
		);

		var entry = Assert.Single(await _fixture.InboxAsync(anna.Id));
		Assert.Equal(InboxEntryKind.Notification, entry.Kind);
		Assert.Equal("Matched", entry.Outcome);
		Assert.Equal(payment.Id, entry.PaymentId);
		Assert.Equal(IngestionPipelineFixture.Sender, entry.From);
		Assert.Null(entry.Body);
	}

	[Fact]
	public async Task Googles_confirmation_keeps_its_body_for_the_owner_to_read()
	{
		var anna = await _fixture.ConnectAsync(Anna, "anna@gmail.com");

		await _fixture.ProcessMessageAsync(
			"forwarding-noreply@google.com",
			"(#123456789) Gmail Forwarding Confirmation",
			"anna@gmail.com has requested to forward mail to you.",
			_fixture.IngestAddressOf(anna)
		);

		var entry = Assert.Single(await _fixture.InboxAsync(anna.Id));
		Assert.Equal(InboxEntryKind.ProviderMessage, entry.Kind);
		Assert.Equal("anna@gmail.com has requested to forward mail to you.", entry.Body);
	}

	[Fact]
	public async Task A_message_nothing_could_be_read_from_is_still_shown()
	{
		var anna = await _fixture.ConnectAsync(Anna, "anna@gmail.com");

		await _fixture.ProcessAsync(
			"Il tuo estratto conto è disponibile.",
			_fixture.IngestAddressOf(anna)
		);

		var entry = Assert.Single(await _fixture.InboxAsync(anna.Id));
		Assert.Equal(InboxEntryKind.Unreadable, entry.Kind);
		Assert.Null(entry.Body);
	}

	[Fact]
	public async Task The_same_message_handled_twice_is_one_entry()
	{
		var anna = await _fixture.ConnectAsync(Anna, "anna@gmail.com");
		var address = _fixture.IngestAddressOf(anna);

		await _fixture.ProcessAsync("Importo: 10,00 EUR", address);
		await _fixture.ProcessAsync("Importo: 10,00 EUR", address);

		Assert.Single(await _fixture.InboxAsync(anna.Id));
	}

	[Fact]
	public async Task A_message_lands_only_in_the_inbox_of_the_address_it_was_sent_to()
	{
		var anna = await _fixture.ConnectAsync(Anna, "anna@gmail.com");
		var marco = await _fixture.ConnectAsync(Marco, "marco@gmail.com");

		await _fixture.ProcessAsync("Importo: 10,00 EUR", _fixture.IngestAddressOf(anna));

		Assert.Single(await _fixture.InboxAsync(anna.Id));
		Assert.Empty(await _fixture.InboxAsync(marco.Id));
	}

	public void Dispose() => _fixture.Dispose();
}
