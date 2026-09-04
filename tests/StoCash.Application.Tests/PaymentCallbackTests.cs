using Microsoft.Extensions.Options;
using StoCash.Domain.Webhooks;

namespace StoCash.Application.Tests;

/// <summary>
/// The callback firing on reconciliation, end to end through
/// <see cref="ReconciliationService"/>.
/// </summary>
public class PaymentCallbackTests : IDisposable
{
	private static readonly Guid Owner = Guid.NewGuid();

	private readonly SqliteTestDatabase _database = new();
	private readonly FakeTimeProvider _timeProvider = new(
		new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
	);
	private readonly TestCallbackNotifier _callbacks = new();
	private readonly PaymentService _paymentService;
	private readonly ReconciliationService _sut;

	public PaymentCallbackTests()
	{
		var options = Options.Create(new PaymentOptions { Expiration = TimeSpan.FromHours(1) });
		_paymentService = new PaymentService(_database.Context, _timeProvider, options);
		_sut = new ReconciliationService(
			_database.Context,
			new PaymentCandidateResolver(_database.Context, options),
			_callbacks.Notifier,
			_timeProvider,
			TestOptions.Reconciliation(),
			TestOptions.Deployment()
		);
	}

	private Task<Payment> CreateAsync(string? callbackUrl) =>
		_paymentService.CreateAsync(Owner, 42.50m, "EUR", null, callbackUrl);

	private PaymentNotification NotificationFor(Payment payment) =>
		new("TestBank", payment.Token, 42.50m, "EUR", null, null, _timeProvider.GetUtcNow());

	[Fact]
	public async Task Reconciling_calls_the_registered_url_with_placeholders_filled()
	{
		var payment = await CreateAsync(
			"https://example.com/paid?token={token}&amount={amount}&secret=s3cr3t"
		);

		await _sut.ReconcileAsync(NotificationFor(payment), Owner);

		var request = Assert.Single(_callbacks.Requests);
		var url = request.RequestUri!.ToString();

		Assert.Contains($"token={payment.Token}", url, StringComparison.Ordinal);
		Assert.Contains("amount=42.50", url, StringComparison.Ordinal);
		Assert.Contains("secret=s3cr3t", url, StringComparison.Ordinal);
	}

	[Fact]
	public async Task Reconciling_signs_the_call_with_the_payment_token()
	{
		var payment = await CreateAsync("https://example.com/paid?token={token}");

		await _sut.ReconcileAsync(NotificationFor(payment), Owner);

		var request = Assert.Single(_callbacks.Requests);
		var header = request.Headers.GetValues(WebhookSignature.HeaderName).Single();

		Assert.True(
			WebhookSignature.Verify(
				payment.Token,
				request.RequestUri!.ToString(),
				header,
				DateTimeOffset.UtcNow
			)
		);
	}

	[Fact]
	public async Task A_payment_without_a_callback_url_calls_nothing()
	{
		var payment = await CreateAsync(null);

		await _sut.ReconcileAsync(NotificationFor(payment), Owner);

		Assert.Empty(_callbacks.Requests);
	}

	/// <summary>
	/// Ingestion is idempotent by design and the same notification can arrive
	/// twice. The second pass reports AlreadyPaid, and must not call the
	/// integrator again — a duplicate "you were paid" is worse than none.
	/// </summary>
	[Fact]
	public async Task A_replayed_notification_does_not_call_the_url_twice()
	{
		var payment = await CreateAsync("https://example.com/paid?token={token}");
		var notification = NotificationFor(payment);

		await _sut.ReconcileAsync(notification, Owner);
		var second = await _sut.ReconcileAsync(notification, Owner);

		Assert.Equal(ReconciliationOutcome.AlreadyPaid, second.Outcome);
		Assert.Single(_callbacks.Requests);
	}

	[Fact]
	public async Task A_successful_call_is_recorded_on_the_payment()
	{
		var payment = await CreateAsync("https://example.com/paid");

		await _sut.ReconcileAsync(NotificationFor(payment), Owner);

		var stored = await _database.Context.Payments.FindAsync(payment.Id);
		Assert.Equal(_timeProvider.GetUtcNow(), stored!.CallbackNotifiedAt);
	}

	/// <summary>
	/// The money arrived regardless of whether the integrator's server was up,
	/// so a failed call must never undo or block the reconciliation.
	/// </summary>
	[Fact]
	public async Task A_failing_call_still_leaves_the_payment_paid()
	{
		var failing = new TestCallbackNotifier(System.Net.HttpStatusCode.InternalServerError);
		var options = Options.Create(new PaymentOptions { Expiration = TimeSpan.FromHours(1) });
		var sut = new ReconciliationService(
			_database.Context,
			new PaymentCandidateResolver(_database.Context, options),
			failing.Notifier,
			_timeProvider,
			TestOptions.Reconciliation(),
			TestOptions.Deployment()
		);

		var payment = await CreateAsync("https://example.com/paid");
		var result = await sut.ReconcileAsync(NotificationFor(payment), Owner);

		Assert.Equal(ReconciliationOutcome.Matched, result.Outcome);

		var stored = await _database.Context.Payments.FindAsync(payment.Id);
		Assert.Equal(PaymentStatus.Paid, stored!.Status);
		Assert.Null(stored.CallbackNotifiedAt);
	}

	public void Dispose() => _database.Dispose();
}
