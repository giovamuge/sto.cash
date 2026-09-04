using Microsoft.Extensions.Options;

namespace StoCash.Application.Tests;

/// <summary>
/// The token half of the ownership rule.
///
/// The token path used to be exempt, documented as "a token is globally unique
/// and is itself the proof". It proves <em>which</em> payment is meant, not
/// that a payment happened, and it is not a secret: it goes in the transfer
/// reference and is rendered on /pay/{token}, so the person who owes the money
/// holds it. Combined with a shared ingest address, that was a complete forgery
/// path.
///
/// The tokenless half is <see cref="ReconciliationServiceOwnerScopingTests"/>.
/// </summary>
public class ReconciliationServiceTokenOwnershipTests : IDisposable
{
	private static readonly Guid Anna = Guid.NewGuid();
	private static readonly Guid Marco = Guid.NewGuid();

	private readonly SqliteTestDatabase _database = new();
	private readonly FakeTimeProvider _timeProvider = new(
		new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
	);
	private readonly PaymentService _paymentService;
	private readonly ReconciliationService _sut;

	private readonly IOptions<PaymentOptions> _paymentOptions = Options.Create(
		new PaymentOptions { Expiration = TimeSpan.FromHours(1) }
	);

	public ReconciliationServiceTokenOwnershipTests()
	{
		_paymentService = new PaymentService(_database.Context, _timeProvider, _paymentOptions);
		_sut = Service(TestOptions.Deployment());
	}

	private ReconciliationService Service(IOptions<DeploymentOptions> deployment) =>
		new(
			_database.Context,
			new PaymentCandidateResolver(_database.Context, _paymentOptions),
			TestCallbackNotifier.Unused(),
			_timeProvider,
			TestOptions.Reconciliation(),
			deployment
		);

	private PaymentNotification TokenNotification(Payment payment) =>
		new(
			"TestBank",
			payment.Token,
			payment.Amount,
			payment.Currency,
			null,
			null,
			_timeProvider.GetUtcNow()
		);

	/// <summary>
	/// The token proves <em>which</em> payment is meant. It does not prove a
	/// payment happened, and it is not secret — it goes in the transfer
	/// reference and is rendered on /pay/{token}, so the payer holds it. In
	/// Cloud mode a message arriving on Anna's ingest address therefore cannot
	/// settle Marco's payment, however exact the token.
	/// </summary>
	[Fact]
	public async Task ATokenMatch_ForAnotherAccount_IsRefused()
	{
		var marcos = await _paymentService.CreateAsync(Marco, 42.50m, "EUR");

		var result = await _sut.ReconcileAsync(TokenNotification(marcos), Anna);

		Assert.Equal(ReconciliationOutcome.TokenOwnerMismatch, result.Outcome);
		Assert.Null(result.PaymentId);

		var untouched = await _database.Context.Payments.FindAsync(marcos.Id);
		Assert.Equal(PaymentStatus.Pending, untouched!.Status);
	}

	/// <summary>
	/// Not TokenNotFound: the distinction is what tells a typo apart from
	/// someone forging a notification for a payment they owe, and only one of
	/// those is worth looking at in the logs.
	/// </summary>
	[Fact]
	public async Task AnUnattributedTokenMessage_IsRefusedRatherThanReportedMissing()
	{
		var marcos = await _paymentService.CreateAsync(Marco, 42.50m, "EUR");

		var result = await _sut.ReconcileAsync(TokenNotification(marcos), ownerUserId: null);

		Assert.Equal(ReconciliationOutcome.TokenOwnerMismatch, result.Outcome);
	}

	[Fact]
	public async Task ATokenMatch_ForTheAttributedAccount_Settles()
	{
		var marcos = await _paymentService.CreateAsync(Marco, 42.50m, "EUR");

		var result = await _sut.ReconcileAsync(TokenNotification(marcos), Marco);

		Assert.Equal(ReconciliationOutcome.Matched, result.Outcome);
		Assert.Equal(marcos.Id, result.PaymentId);
	}

	/// <summary>
	/// SelfHosted has no untrusted hop to attribute: the operator owns the
	/// ingestion mailbox, so everything in it is theirs and the token path
	/// keeps working with no separate owner at all.
	/// </summary>
	[Fact]
	public async Task InSelfHostedMode_ATokenMatch_NeedsNoAttribution()
	{
		var marcos = await _paymentService.CreateAsync(Marco, 42.50m, "EUR");

		var selfHosted = Service(TestOptions.Deployment(DeploymentMode.SelfHosted));

		var result = await selfHosted.ReconcileAsync(TokenNotification(marcos), ownerUserId: null);

		Assert.Equal(ReconciliationOutcome.Matched, result.Outcome);
	}

	public void Dispose() => _database.Dispose();
}
