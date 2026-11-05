using BenchmarkDotNet.Attributes;
using Microsoft.EntityFrameworkCore;
using StoCash.Api.Contracts;
using StoCash.Application.Mailboxes;
using StoCash.Application.Payouts;

namespace StoCash.Benchmarks;

/// <summary>
/// What <c>GET /pay/{token}</c> costs below the HTTP layer: normalize the
/// token the payer typed, find the payment by it, resolve the account to pay
/// into, build the minimal public response. The only route an anonymous caller
/// can read from, so the one most exposed to being hit in volume.
///
/// Each call gets a fresh DbContext, as a request does. The lookup is
/// <c>PublicPaymentEndpoints.FindAsync</c>, which is private, so it is
/// mirrored here and has to be kept in step by hand.
/// </summary>
[MemoryDiagnoser]
public class PayerPageBenchmarks
{
	private const string UnknownToken = "PAY-ZZZZZZZZ";

	private readonly FakeTimeProvider _time = new(SampleNotifications.ReceivedAt);
	private PayerPageFixture _fixture = null!;

	internal PayerPageFixture Fixture => _fixture;

	[GlobalSetup]
	public void Setup() => _fixture = new PayerPageFixture(payments: 1000);

	[GlobalCleanup]
	public void Cleanup() => _fixture.Dispose();

	[Benchmark(Baseline = true, Description = "payment, then the owner's default account")]
	public Task<PublicPaymentResponse?> DefaultAccount() => GetAsync(_fixture.DefaultToken);

	[Benchmark(Description = "payment, then the account it names")]
	public Task<PublicPaymentResponse?> NamedAccount() => GetAsync(_fixture.NamedToken);

	[Benchmark(Description = "unknown token: the payment lookup alone")]
	public Task<PublicPaymentResponse?> Unknown() => GetAsync(UnknownToken);

	private async Task<PublicPaymentResponse?> GetAsync(string token)
	{
		await using var db = _fixture.NewContext();

		var normalized = token.Replace("-", "", StringComparison.Ordinal).Trim().ToUpperInvariant();
		var payment = await db.Payments.SingleOrDefaultAsync(candidate =>
			candidate.Token == normalized
		);
		if (payment is null)
		{
			return null;
		}

		var payee = await new PayoutAccountService(
			db,
			_time,
			new MailboxRemovalService(db)
		).ResolveForPaymentAsync(payment.OwnerUserId, payment.PayoutAccountId);

		return PublicPaymentResponse.FromDomain(payment, payee);
	}
}
