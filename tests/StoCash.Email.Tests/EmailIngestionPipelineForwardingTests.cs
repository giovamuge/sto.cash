using StoCash.Email.Ingestion;

namespace StoCash.Email.Tests;

/// <summary>
/// Google's forwarding confirmation going through the real pipeline.
///
/// It arrives on the ingest address directly, before any filter exists,
/// carrying the code Gmail refuses to forward without. It has to be absorbed
/// ahead of source matching, and it must never reach reconciliation: it is
/// Google talking about a mailbox, not a bank talking about money.
/// </summary>
public class EmailIngestionPipelineForwardingTests : IDisposable
{
	private const string Google = "forwarding-noreply@google.com";

	private static readonly Guid Anna = Guid.NewGuid();

	private readonly IngestionPipelineFixture _fixture = new();

	[Fact]
	public async Task The_confirmation_is_absorbed_and_its_code_stored_on_the_right_mailbox()
	{
		var anna = await _fixture.ConnectAsync(Anna, "anna@gmail.com");
		var annas = await _fixture.Payments.CreateAsync(Anna, 42.50m, "EUR");

		var result = await _fixture.ProcessMessageAsync(
			Google,
			"(#123456789) Gmail Forwarding Confirmation - Receive Mail from anna@gmail.com",
			"anna@gmail.com has requested to forward mail to you.\n"
				+ "https://mail-settings.google.com/mail/vf-ANGjdJ8-abc\n",
			_fixture.IngestAddressOf(anna)
		);

		Assert.Equal(MessageIngestionOutcome.ForwardingConfirmation, result.Outcome);
		Assert.Null(result.Reconciliation);

		var stored = await _fixture.ReloadAsync(anna.Id);
		Assert.Equal("123456789", stored.ForwardingConfirmationCode);

		// Nothing about it may touch a payment.
		Assert.Equal(PaymentStatus.Pending, await _fixture.StatusOf(annas.Id));
	}

	/// <summary>
	/// Google's message quotes the user's own address and can carry numbers
	/// that look like amounts. It must be recognised by its sender and stopped
	/// there, never parsed as a notification.
	/// </summary>
	[Fact]
	public async Task A_confirmation_quoting_an_amount_never_reaches_reconciliation()
	{
		var anna = await _fixture.ConnectAsync(Anna, "anna@gmail.com");
		var annas = await _fixture.Payments.CreateAsync(Anna, 42.50m, "EUR");

		var result = await _fixture.ProcessMessageAsync(
			Google,
			"(#123456789) Gmail Forwarding Confirmation",
			"Importo: 42,50 EUR\nConfirmation code: 123456789",
			_fixture.IngestAddressOf(anna)
		);

		Assert.Equal(MessageIngestionOutcome.ForwardingConfirmation, result.Outcome);
		Assert.Equal(PaymentStatus.Pending, await _fixture.StatusOf(annas.Id));
	}

	/// <summary>
	/// Delivered to nobody's address, it is discarded like anything else — the
	/// interception happens after attribution, not instead of it.
	/// </summary>
	[Fact]
	public async Task An_unattributed_confirmation_is_discarded()
	{
		var anna = await _fixture.ConnectAsync(Anna, "anna@gmail.com");

		var result = await _fixture.ProcessMessageAsync(
			Google,
			"(#123456789) Gmail Forwarding Confirmation",
			"Confirmation code: 123456789",
			deliveredTo: null
		);

		Assert.Equal(MessageIngestionOutcome.Unattributable, result.Outcome);
		Assert.Null((await _fixture.ReloadAsync(anna.Id)).ForwardingConfirmationCode);
	}

	public void Dispose() => _fixture.Dispose();
}
