using StoCash.Email.Ingestion;

namespace StoCash.Email.Tests;

/// <summary>
/// What happens to a message no ingest address claims.
///
/// It is discarded before anything reads its contents, which is the point: a
/// catch-all accepts mail from the whole internet, and a body is written by
/// whoever can get mail into it. The counterpart is SelfHosted, where the
/// operator owns the mailbox and there is no untrusted hop to attribute at
/// all — the same message is theirs by definition.
/// </summary>
public class EmailIngestionPipelineDiscardTests : IDisposable
{
	private static readonly Guid Anna = Guid.NewGuid();

	private readonly IngestionPipelineFixture _fixture = new();

	[Fact]
	public async Task AMessageWithNoRecipient_IsDiscarded()
	{
		await _fixture.ConnectAsync(Anna, "anna@gmail.com");
		var annas = await _fixture.Payments.CreateAsync(Anna, 42.50m, "EUR");

		var result = await _fixture.ProcessAsync("Importo: 42,50 EUR", deliveredTo: null);

		Assert.Equal(MessageIngestionOutcome.Unattributable, result.Outcome);
		Assert.Equal(PaymentStatus.Pending, await _fixture.StatusOf(annas.Id));
	}

	[Fact]
	public async Task AMessageOnAnAddressStoCashNeverIssued_IsDiscarded()
	{
		await _fixture.ConnectAsync(Anna, "anna@gmail.com");
		var annas = await _fixture.Payments.CreateAsync(Anna, 42.50m, "EUR");

		var result = await _fixture.ProcessAsync(
			"Importo: 42,50 EUR",
			$"v01aaaaaaaaaaaaa@{TestOptions.IngestDomain}"
		);

		Assert.Equal(MessageIngestionOutcome.Unattributable, result.Outcome);
		Assert.Equal(PaymentStatus.Pending, await _fixture.StatusOf(annas.Id));
	}

	[Fact]
	public async Task AWellFormedAddressOnAnotherDomain_IsDiscarded()
	{
		var anna = await _fixture.ConnectAsync(Anna, "anna@gmail.com");
		var annas = await _fixture.Payments.CreateAsync(Anna, 42.50m, "EUR");

		var localPart = _fixture.IngestAddressOf(anna).Split('@')[0];
		var result = await _fixture.ProcessAsync(
			"Importo: 42,50 EUR",
			$"{localPart}@attacker.example"
		);

		Assert.Equal(MessageIngestionOutcome.Unattributable, result.Outcome);
		Assert.Equal(PaymentStatus.Pending, await _fixture.StatusOf(annas.Id));
	}

	[Fact]
	public async Task InSelfHostedMode_AMessageWithNoRecipient_IsStillProcessed()
	{
		await _fixture.ConnectAsync(Anna, "anna@gmail.com");
		var annas = await _fixture.Payments.CreateAsync(Anna, 42.50m, "EUR");

		var result = await _fixture.ProcessAsync(
			"Importo: 42,50 EUR",
			deliveredTo: null,
			DeploymentMode.SelfHosted
		);

		Assert.Equal(MessageIngestionOutcome.Reconciled, result.Outcome);
		Assert.Equal(PaymentStatus.Paid, await _fixture.StatusOf(annas.Id));
	}

	public void Dispose() => _fixture.Dispose();
}
