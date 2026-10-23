using StoCash.Application.Reconciliation;
using StoCash.Domain.Mailboxes;
using StoCash.Email.Ingestion;

namespace StoCash.Email.Tests;

/// <summary>
/// A message pushed by the relay is attributed by the envelope recipient the
/// relay signed, and by nothing inside the message. Over IMAP the recipient
/// has to be read back out of Delivered-To/X-Original-To, which whoever writes
/// the message can also write; here those headers are only content.
/// </summary>
public class RelayedEmailReceiverTests : IDisposable
{
	private static readonly Guid Anna = Guid.NewGuid();
	private static readonly Guid Marco = Guid.NewGuid();

	private readonly IngestionPipelineFixture _fixture = new();

	private static string Mime(string body, string? deliveredTo = null) =>
		(deliveredTo is null ? "" : $"Delivered-To: {deliveredTo}\r\n")
		+ $"X-Original-To: {deliveredTo ?? "someone@example.com"}\r\n"
		+ $"From: Intesa Sanpaolo <{IngestionPipelineFixture.Sender}>\r\n"
		+ "To: customer@gmail.com\r\n"
		+ "Subject: Bonifico ricevuto\r\n"
		+ "Date: Thu, 01 Jan 2026 00:00:00 +0000\r\n"
		+ "Content-Type: text/plain; charset=utf-8\r\n"
		+ "\r\n"
		+ body
		+ "\r\n";

	[Fact]
	public async Task AMessageForAConnectedMailbox_SettlesThatAccountsPayment()
	{
		var marco = await _fixture.ConnectAsync(Marco, "marco@gmail.com");
		var payment = await _fixture.Payments.CreateAsync(Marco, 42.50m, "EUR");

		var result = await _fixture.RelayAsync(
			Mime($"Importo: 42,50 EUR\r\nCausale: {payment.Token}"),
			_fixture.IngestAddressOf(marco)
		);

		Assert.Equal(MessageIngestionOutcome.Reconciled, result.Outcome);
		Assert.Equal(PaymentStatus.Paid, await _fixture.StatusOf(payment.Id));
	}

	/// <summary>
	/// The forgery the relay path exists to close: a message written by
	/// someone holding their own ingest address, with a Delivered-To naming
	/// Marco's. Over IMAP that header would decide; here the signed envelope
	/// says it reached Anna, so Marco's payment is untouched.
	/// </summary>
	[Fact]
	public async Task AForgedDeliveredToHeader_DoesNotMoveTheMessageToAnotherAccount()
	{
		var anna = await _fixture.ConnectAsync(Anna, "anna@gmail.com");
		var marco = await _fixture.ConnectAsync(Marco, "marco@gmail.com");
		var marcos = await _fixture.Payments.CreateAsync(Marco, 42.50m, "EUR");

		var result = await _fixture.RelayAsync(
			Mime(
				$"Importo: 42,50 EUR\r\nCausale: {marcos.Token}",
				deliveredTo: _fixture.IngestAddressOf(marco)
			),
			_fixture.IngestAddressOf(anna)
		);

		Assert.Equal(
			ReconciliationOutcome.TokenOwnerMismatch,
			result.Reconciliation!.Value.Outcome
		);
		Assert.Equal(PaymentStatus.Pending, await _fixture.StatusOf(marcos.Id));
	}

	/// <summary>
	/// Catch-all dictionary traffic: a well-formed address on the ingest
	/// domain that no connected mailbox holds is discarded before the message
	/// is parsed at all, so even bytes that are not MIME throw nothing.
	/// </summary>
	[Fact]
	public async Task AnAddressNobodyHolds_IsDiscardedWithoutReadingTheMessage()
	{
		await _fixture.ConnectAsync(Marco, "marco@gmail.com");

		var result = await _fixture.RelayAsync(
			"\u0000 not a message at all",
			IngestAddress.For(
				Guid.NewGuid(),
				System.Text.Encoding.UTF8.GetBytes("test-ingest-server-key"),
				TestOptions.IngestDomain
			)
		);

		Assert.Equal(MessageIngestionOutcome.Unattributable, result.Outcome);
	}

	/// <summary>
	/// A directly connected (Gmail API) mailbox has an address only as an
	/// internal label. Nothing is ever meant to be delivered to it, so the
	/// relay treats it as nobody's.
	/// </summary>
	[Fact]
	public async Task A_directly_connected_mailbox_receives_nothing_through_the_relay()
	{
		var marco = await _fixture.ConnectAsync(Marco, "marco@gmail.com");
		marco.ConnectDirect(DateTimeOffset.UtcNow);
		await _fixture.SaveAsync();
		var payment = await _fixture.Payments.CreateAsync(Marco, 42.50m, "EUR");

		var result = await _fixture.RelayAsync(
			Mime($"Importo: 42,50 EUR\r\nCausale: {payment.Token}"),
			_fixture.IngestAddressOf(marco)
		);

		Assert.Equal(MessageIngestionOutcome.Unattributable, result.Outcome);
		Assert.Equal(PaymentStatus.Pending, await _fixture.StatusOf(payment.Id));
	}

	public void Dispose() => _fixture.Dispose();
}
