using System.Net;
using StoCash.Email.Ingestion;

namespace StoCash.Email.Tests;

/// <summary>
/// On the relay the integrator hears about the one payment a message settled,
/// right after that message — and a destination that fails changes nothing
/// about the message being accepted.
/// </summary>
public sealed class CallbackDeliveryOnRelayTests : IAsyncLifetime
{
	private static readonly Guid Owner = Guid.NewGuid();
	private const string Url = "https://integrator.example/paid?token={token}";

	private SqliteAuthTestDatabase _auth = null!;

	public async Task InitializeAsync() => _auth = await SqliteAuthTestDatabase.CreateAsync();

	public async Task DisposeAsync() => await _auth.DisposeAsync();

	[Fact]
	public async Task The_relay_calls_back_for_the_one_payment_its_message_settled()
	{
		var callbacks = new TestCallbackNotifier(connections: _auth.Connections);
		using var fixture = new IngestionPipelineFixture(callbacks);
		var mailbox = await fixture.ConnectAsync(Owner, "anna@gmail.com");
		var payment = await fixture.Payments.CreateAsync(Owner, 42.50m, "EUR", callbackUrl: Url);

		var result = await fixture.RelayAsync(
			RelayedMime(payment),
			fixture.IngestAddressOf(mailbox)
		);

		Assert.Equal(MessageIngestionOutcome.Reconciled, result.Outcome);
		Assert.Single(callbacks.Requests);
	}

	[Fact]
	public async Task A_relayed_message_whose_callback_fails_is_still_accepted_and_the_callback_stays_owed()
	{
		var callbacks = new TestCallbackNotifier(
			HttpStatusCode.BadGateway,
			connections: _auth.Connections
		);
		using var fixture = new IngestionPipelineFixture(callbacks);
		var mailbox = await fixture.ConnectAsync(Owner, "anna@gmail.com");
		var payment = await fixture.Payments.CreateAsync(Owner, 42.50m, "EUR", callbackUrl: Url);

		var result = await fixture.RelayAsync(
			RelayedMime(payment),
			fixture.IngestAddressOf(mailbox)
		);

		Assert.Equal(MessageIngestionOutcome.Reconciled, result.Outcome);
		Assert.Equal(PaymentStatus.Paid, await fixture.StatusOf(payment.Id));
		Assert.Single(callbacks.Requests);
	}

	private static string RelayedMime(Payment payment) =>
		"From: noreply@intesasanpaolo.com\r\nSubject: Bonifico\r\nContent-Type: text/plain\r\n\r\n"
		+ $"Importo: 42,50 EUR\r\nCausale: {payment.Token}\r\n";
}
