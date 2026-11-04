using StoCash.Application.Reconciliation;
using StoCash.Email.Ingestion;

namespace StoCash.Email.Tests;

/// <summary>
/// The cross-tenant defect, at the layer that fixes it.
///
/// Two customers of the same bank share a sender pattern. Matching on the
/// From header across every owner's sources meant whoever registered
/// "@intesasanpaolo.com" first was credited with every forwarded Intesa
/// notification, whoever forwarded it. Attribution now comes from the ingest
/// address the message was delivered to, and the sender only picks which of
/// that account's own sources it is.
///
/// What happens to a message no address claims is
/// <see cref="EmailIngestionPipelineDiscardTests"/>.
/// </summary>
public class EmailIngestionPipelineAttributionTests : IDisposable
{
	private static readonly Guid Anna = Guid.NewGuid();
	private static readonly Guid Marco = Guid.NewGuid();

	private readonly IngestionPipelineFixture _fixture = new();

	/// <summary>
	/// The token names Marco's payment. The address says the message reached
	/// Anna. Anna does not get to settle it — and the integrator hears
	/// nothing, which is the half that would have been irreversible.
	/// </summary>
	[Fact]
	public async Task ATokenDeliveredToTheWrongIngestAddress_SettlesNothing()
	{
		var anna = await _fixture.ConnectAsync(Anna, "anna@gmail.com");
		await _fixture.ConnectAsync(Marco, "marco@gmail.com");

		var marcos = await _fixture.Payments.CreateAsync(
			Marco,
			42.50m,
			"EUR",
			callbackUrl: "https://integrator.example/paid"
		);

		var result = await _fixture.ProcessAsync(
			$"Importo: 42,50 EUR\nCausale: {marcos.Token}",
			_fixture.IngestAddressOf(anna)
		);

		Assert.Equal(MessageIngestionOutcome.Reconciled, result.Outcome);
		Assert.Equal(
			ReconciliationOutcome.TokenOwnerMismatch,
			result.Reconciliation!.Value.Outcome
		);
		Assert.Equal(PaymentStatus.Pending, await _fixture.StatusOf(marcos.Id));
		await _fixture.DeliverCallbacksAsync();
		Assert.Empty(_fixture.Callbacks.Requests);
	}

	/// <summary>
	/// Both own a source for the same bank. The forwarded notification is
	/// identical apart from where it was delivered, and that is enough.
	/// </summary>
	[Fact]
	public async Task TwoOwnersOfTheSameBank_DoNotReceiveEachOthersNotifications()
	{
		var anna = await _fixture.ConnectAsync(Anna, "anna@gmail.com");
		await _fixture.ConnectAsync(Marco, "marco@gmail.com");

		var annas = await _fixture.Payments.CreateAsync(Anna, 42.50m, "EUR");
		var marcos = await _fixture.Payments.CreateAsync(Marco, 42.50m, "EUR");

		await _fixture.ProcessAsync("Importo: 42,50 EUR", _fixture.IngestAddressOf(anna));

		Assert.Equal(PaymentStatus.Paid, await _fixture.StatusOf(annas.Id));
		Assert.Equal(PaymentStatus.Pending, await _fixture.StatusOf(marcos.Id));
	}

	/// <summary>
	/// Mirrored, because "the first account registered wins" would pass the
	/// test above by accident if the order happened to favour it.
	/// </summary>
	[Fact]
	public async Task TheSecondAccountToRegisterABank_StillReceivesItsOwnNotifications()
	{
		await _fixture.ConnectAsync(Anna, "anna@gmail.com");
		var marco = await _fixture.ConnectAsync(Marco, "marco@gmail.com");

		var annas = await _fixture.Payments.CreateAsync(Anna, 42.50m, "EUR");
		var marcos = await _fixture.Payments.CreateAsync(Marco, 42.50m, "EUR");

		await _fixture.ProcessAsync("Importo: 42,50 EUR", _fixture.IngestAddressOf(marco));

		Assert.Equal(PaymentStatus.Paid, await _fixture.StatusOf(marcos.Id));
		Assert.Equal(PaymentStatus.Pending, await _fixture.StatusOf(annas.Id));
	}

	public void Dispose() => _fixture.Dispose();
}
