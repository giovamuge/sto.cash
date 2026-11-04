namespace StoCash.Benchmarks;

/// <summary>
/// The payer-page benchmarks differ in which account the page resolves, so
/// each is checked by the account that came back: the default one carries the
/// bank details, the named one is the PayPal account, and an unknown token
/// stops after the lookup with nothing to show.
/// </summary>
internal static partial class BenchmarkSanityCheck
{
	private static async Task<int> CheckPayerPageAsync()
	{
		var benchmarks = new PayerPageBenchmarks();
		benchmarks.Setup();

		try
		{
			var viaDefault = await benchmarks.DefaultAccount();
			var viaName = await benchmarks.NamedAccount();
			var unknown = await benchmarks.Unknown();

			return Report(
					viaDefault?.Payee is { Iban: not null, PayPalHandle: null },
					"payer page, payment without an account of its own",
					$"payee iban {viaDefault?.Payee?.Iban ?? "none"}"
				)
				+ Report(
					viaName?.Payee is { PayPalHandle: not null, Iban: null },
					"payer page, payment that names its account",
					$"payee paypal {viaName?.Payee?.PayPalHandle ?? "none"}"
				)
				+ Report(
					unknown is null,
					"payer page, unknown token",
					unknown is null ? "no payment" : "found a payment"
				);
		}
		finally
		{
			benchmarks.Cleanup();
		}
	}
}
