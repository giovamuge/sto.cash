using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StoCash.Application.Payments;

namespace StoCash.Benchmarks;

/// <summary>
/// A reconciliation service over a real SQLite database, seeded with a chosen
/// number of pending payments that all share an amount.
///
/// Rebuilt for every measured invocation, because reconciling is not
/// idempotent in the way a benchmark needs: the first call settles the payment
/// and every call after it takes the much cheaper AlreadyPaid path. Measuring
/// that would report a number for work the ingestion path never does.
/// </summary>
internal sealed class ReconciliationFixture : IDisposable
{
	private const string TokenAlphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

	private readonly SqliteTestDatabase _database = new();

	public ReconciliationFixture(int pendingPayments, bool withPayerDetails = false)
	{
		var options = Options.Create(
			new PaymentOptions
			{
				Expiration = TimeSpan.FromHours(48),
				FallbackMatchWindow = TimeSpan.FromHours(48),
			}
		);

		Service = new ReconciliationService(
			_database.Context,
			new PaymentCandidateResolver(_database.Context, options),
			TestOptions.Reconciliation(),
			TestOptions.Deployment()
		);

		for (var index = 0; index < pendingPayments; index++)
		{
			// One payment carries the name the notification will quote, so the
			// ranking has something to separate the candidates by. The rest are
			// identical, which is what makes the search expensive.
			_database.Context.Payments.Add(
				Payment.Create(
					Owner,
					42.50m,
					"EUR",
					Token(index),
					SampleNotifications.ReceivedAt.AddHours(-1),
					TimeSpan.FromHours(48),
					expectedPayerIban: withPayerDetails ? Iban(index) : null,
					payerName: index == 0 ? "Mario Rossi" : $"Cliente {index}"
				)
			);
		}

		_database.Context.SaveChanges();

		// Seeding leaves every payment tracked, and SaveChanges walks the
		// tracker. Production never starts a cycle in that state — the context
		// is scoped to the cycle and only holds what a query returned — so
		// leaving it would measure the fixture rather than the code.
		_database.Context.ChangeTracker.Clear();

		MatchedToken = Token(0);
	}

	/// <summary>The IBAN the first payment expects when seeded with payer details.</summary>
	public static string MatchedIban { get; } = Iban(0);

	public static Guid Owner { get; } = Guid.NewGuid();

	public ReconciliationService Service { get; }

	/// <summary>The token of the one payment a token-carrying notification names.</summary>
	public string MatchedToken { get; }

	private static string Iban(int index) => $"IT60X0542811101{index:D12}";

	/// <summary>Base-32 over the token alphabet, so seeded tokens are distinct.</summary>
	private static string Token(int index)
	{
		Span<char> token = stackalloc char[11];
		"PAY".CopyTo(token);

		var remaining = index;
		for (var position = 7; position >= 0; position--)
		{
			token[3 + position] = TokenAlphabet[remaining % TokenAlphabet.Length];
			remaining /= TokenAlphabet.Length;
		}

		return new string(token);
	}

	public void Dispose() => _database.Dispose();
}
