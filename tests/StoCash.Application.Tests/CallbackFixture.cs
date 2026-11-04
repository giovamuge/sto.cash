using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using StoCash.Application.Webhooks;

namespace StoCash.Application.Tests;

/// <summary>
/// A reconciliation service whose callbacks are captured rather than sent,
/// over both halves of the database: payments in the EF context, the account
/// whose signing key the delivery is signed with in the identity one.
///
/// Built through an async factory rather than a constructor because the
/// identity store needs a real, migrated SQLite database — see
/// <see cref="SqliteAuthTestDatabase"/> for why it cannot be a plain
/// <c>:memory:</c> one.
/// </summary>
internal sealed class CallbackFixture : IAsyncDisposable
{
	private readonly SqliteTestDatabase _database;
	private readonly SqliteAuthTestDatabase _auth;

	private CallbackFixture(
		SqliteTestDatabase database,
		SqliteAuthTestDatabase auth,
		TestCallbackNotifier callbacks
	)
	{
		_database = database;
		_auth = auth;
		Callbacks = callbacks;

		var options = Options.Create(new PaymentOptions { Expiration = TimeSpan.FromHours(1) });

		Users = new UserStore(auth.Connections);
		Secrets = new WebhookSecretService(Users, Time);
		Payments = new PaymentService(database.Context, Time, options);
		Delivery = Deliverer(database.Context);
		Service = new ReconciliationService(
			database.Context,
			new PaymentCandidateResolver(database.Context, options),
			TestOptions.Reconciliation(),
			TestOptions.Deployment()
		);
	}

	internal static async Task<CallbackFixture> CreateAsync(
		HttpStatusCode status = HttpStatusCode.OK
	)
	{
		var database = new SqliteTestDatabase();
		var auth = await SqliteAuthTestDatabase.CreateAsync();

		return new CallbackFixture(
			database,
			auth,
			new TestCallbackNotifier(status, connections: auth.Connections)
		);
	}

	internal FakeTimeProvider Time { get; } =
		new(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));

	internal TestCallbackNotifier Callbacks { get; }

	internal UserStore Users { get; }

	internal WebhookSecretService Secrets { get; }

	internal PaymentService Payments { get; }

	internal ReconciliationService Service { get; }

	internal PaymentCallbackDelivery Delivery { get; }

	/// <summary>
	/// A deliverer over the same callbacks, on a context of its own — a second
	/// process reading the same database.
	/// </summary>
	internal PaymentCallbackDelivery Deliverer(StoCashDbContext context) =>
		new(context, Callbacks.Notifier, Time, NullLogger<PaymentCallbackDelivery>.Instance);

	internal StoCashDbContext OtherContext() => _database.CreateContext();

	internal async Task ReconcileAndDeliverAsync(Payment payment, Guid owner)
	{
		await Service.ReconcileAsync(NotificationFor(payment), owner);
		await Delivery.DeliverPendingAsync();
	}

	internal StoCashDbContext Context => _database.Context;

	/// <summary>
	/// A registered account to own the payments. It has to exist in the
	/// identity store, not just as a Guid, because that is where the signing
	/// key is read from.
	/// </summary>
	internal async Task<Guid> AddOwnerAsync()
	{
		var user = User.Register(
			$"anna-{Guid.NewGuid():N}@example.com",
			"Anna",
			"v1.210000.c2FsdA==.aGFzaA==",
			Time.GetUtcNow()
		);

		await Users.AddAsync(user);
		return user.Id;
	}

	internal Task<Payment> CreatePaymentAsync(Guid owner, string? callbackUrl) =>
		Payments.CreateAsync(owner, 42.50m, "EUR", null, callbackUrl);

	internal PaymentNotification NotificationFor(Payment payment) =>
		new("TestBank", payment.Token, 42.50m, "EUR", null, null, Time.GetUtcNow());

	public async ValueTask DisposeAsync()
	{
		_database.Dispose();
		await _auth.DisposeAsync();
	}
}
