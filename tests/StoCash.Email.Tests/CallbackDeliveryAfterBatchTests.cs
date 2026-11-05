using System.Net;
using Microsoft.EntityFrameworkCore;
using StoCash.Application.Webhooks;
using StoCash.Email.Ingestion;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Email.Tests;

/// <summary>
/// In a worker run the integrator hears about a settled payment after the whole
/// batch has been processed, and a destination that is down or wrong changes
/// nothing about the mail; the relay's side is
/// <see cref="CallbackDeliveryOnRelayTests"/>.
/// </summary>
public sealed class CallbackDeliveryAfterBatchTests : IAsyncLifetime
{
	private static readonly Guid Owner = Guid.NewGuid();
	private const string Url = "https://integrator.example/paid?token={token}";

	private SqliteAuthTestDatabase _auth = null!;

	public async Task InitializeAsync() => _auth = await SqliteAuthTestDatabase.CreateAsync();

	public async Task DisposeAsync() => await _auth.DisposeAsync();

	[Fact]
	public async Task A_worker_run_calls_the_integrators_only_after_every_message_was_processed()
	{
		var paidWhenCalled = new List<int>();
		IngestionRunnerFixture? fixture = null;
		var callbacks = new TestCallbackNotifier(
			connections: _auth.Connections,
			onRequest: _ => paidWhenCalled.Add(PaidCount(fixture!))
		);
		fixture = new IngestionRunnerFixture(callbacks, DeploymentMode.SelfHosted);
		using var _ = fixture;
		var first = await PendingAsync(fixture, 10m);
		var second = await PendingAsync(fixture, 20m);

		var outcome = await fixture
			.CreateRunner(
				StubMailboxEmailReceiver.Returning(
					Message($"Token: {first.Token}"),
					Message($"Token: {second.Token}")
				)
			)
			.RunOnceAsync();

		Assert.Equal(2, outcome.MessagesProcessed);
		Assert.Equal([2, 2], paidWhenCalled);
	}

	[Fact]
	public async Task A_destination_that_fails_leaves_the_mail_processed_and_the_callback_owed()
	{
		var callbacks = new TestCallbackNotifier(
			HttpStatusCode.InternalServerError,
			connections: _auth.Connections
		);
		using var fixture = new IngestionRunnerFixture(callbacks, DeploymentMode.SelfHosted);
		var payment = await PendingAsync(fixture, 10m);

		var outcome = await fixture
			.CreateRunner(StubMailboxEmailReceiver.Returning(Message($"Token: {payment.Token}")))
			.RunOnceAsync();

		Assert.Equal(EmailIngestionStatus.Completed, outcome.Status);
		var stored = await StoredAsync(fixture.Context, payment);
		Assert.Equal(PaymentStatus.Paid, stored.Status);
		Assert.Equal(Payment.MaxCallbackAttempts - 1, stored.CallbackAttemptsLeft);
	}

	[Fact]
	public async Task A_callback_that_failed_is_tried_again_by_the_next_run_and_not_after_it_succeeds()
	{
		var callbacks = new TestCallbackNotifier(
			HttpStatusCode.InternalServerError,
			connections: _auth.Connections
		);
		using var fixture = new IngestionRunnerFixture(callbacks, DeploymentMode.SelfHosted);
		var payment = await PendingAsync(fixture, 10m);
		await fixture
			.CreateRunner(StubMailboxEmailReceiver.Returning(Message($"Token: {payment.Token}")))
			.RunOnceAsync();

		callbacks.Status = HttpStatusCode.OK;
		await fixture.CreateRunner(StubMailboxEmailReceiver.Returning()).RunOnceAsync();
		await fixture.CreateRunner(StubMailboxEmailReceiver.Returning()).RunOnceAsync();

		Assert.Equal(2, callbacks.Requests.Count);
		var stored = await StoredAsync(fixture.Context, payment);
		Assert.NotNull(stored.CallbackNotifiedAt);
	}

	private static async Task<Payment> PendingAsync(IngestionRunnerFixture fixture, decimal amount)
	{
		var payments = new PaymentService(
			fixture.Context,
			fixture.Time,
			Options.Create(new PaymentOptions())
		);
		return await payments.CreateAsync(Owner, amount, "EUR", callbackUrl: Url);
	}

	private static int PaidCount(IngestionRunnerFixture fixture) =>
		fixture.Context.Payments.AsNoTracking().Count(p => p.Status == PaymentStatus.Paid);

	private static async Task<Payment> StoredAsync(StoCashDbContext context, Payment payment) =>
		await context.Payments.AsNoTracking().SingleAsync(p => p.Id == payment.Id);

	private static EmailMessage Message(string body) =>
		new(
			"notifications@testbank.example",
			"Payment received",
			body,
			DateTimeOffset.UnixEpoch.AddYears(56)
		);
}
