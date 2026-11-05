using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using StoCash.Domain.Payouts;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Benchmarks;

/// <summary>
/// A database of payments and payout accounts, and a way to get a fresh
/// DbContext on it for each request, as the host's scoped AddDbContext does.
///
/// Not <see cref="SqliteTestDatabase"/>: that keeps every context it creates
/// until it is disposed, which is right for a test and a leak for a benchmark
/// that opens one per invocation. The tracker has to start empty each time as
/// well — a long-lived context would answer the second lookup from its identity
/// map without materializing anything.
/// </summary>
internal sealed class PayerPageFixture : IDisposable
{
	private const int Owners = 50;

	private readonly SqliteConnection _connection = new("Data Source=:memory:");
	private readonly DbContextOptions<StoCashDbContext> _options;

	public PayerPageFixture(int payments)
	{
		_connection.Open();
		_options = new DbContextOptionsBuilder<StoCashDbContext>()
			.UseSqlite(_connection)
			.AddInterceptors(RowVersionInterceptor.Instance)
			.Options;

		using var db = NewContext();
		db.Database.EnsureCreated();

		var now = SampleNotifications.ReceivedAt;
		var bank = new PayoutDetails(
			Iban: "IT60X0542811101000000123456",
			HolderName: "Mario Rossi"
		);
		var accounts = new (Guid Owner, PayoutAccount Default, PayoutAccount Other)[Owners];

		for (var owner = 0; owner < Owners; owner++)
		{
			var id = Guid.NewGuid();
			accounts[owner] = (
				id,
				PayoutAccount.Create(id, "Conto principale", now, bank, isDefault: true),
				PayoutAccount.Create(id, "PayPal", now, new PayoutDetails(PayPalHandle: "mario"))
			);
			db.PayoutAccounts.AddRange(accounts[owner].Default, accounts[owner].Other);
		}

		// Even payments name the owner's second account, odd ones leave it to
		// the default: the two lookups the page has to serve.
		for (var index = 0; index < payments; index++)
		{
			var (owner, _, other) = accounts[index % Owners];
			var token = PaymentTokenGenerator.Generate();
			var names = index % 2 == 0;

			db.Payments.Add(
				Payment.Create(
					owner,
					42.50m,
					"EUR",
					token,
					now,
					TimeSpan.FromDays(30),
					payoutAccountId: names ? other.Id : null,
					description: "Cena di sabato"
				)
			);

			if (names)
			{
				NamedToken = Display(token);
			}
			else
			{
				DefaultToken = Display(token);
			}
		}

		db.SaveChanges();
	}

	/// <summary>A payment that names a payout account of its own.</summary>
	public string NamedToken { get; private set; } = string.Empty;

	/// <summary>A payment that names none, and so gets the owner's default.</summary>
	public string DefaultToken { get; private set; } = string.Empty;

	public StoCashDbContext NewContext() => new(_options);

	/// <summary>The dashed form a payer sees and types back (PAY-X7K29Q4M).</summary>
	private static string Display(string token) => token.Insert(3, "-");

	public void Dispose() => _connection.Dispose();
}
