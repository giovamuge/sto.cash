using Microsoft.Extensions.Options;
using StoCash.Application.Banking;
using StoCash.Application.Configuration;
using StoCash.Application.Security;

namespace StoCash.TestSupport;

/// <summary>Bank connections for tests, over a scripted Enable Banking.</summary>
public static class TestBanks
{
	public static SecretProtector Protector { get; } =
		new(
			Options.Create(
				new SecurityOptions
				{
					EncryptionKey = Convert.ToBase64String(
						Enumerable.Range(0, 32).Select(i => (byte)i).ToArray()
					),
				}
			)
		);

	public static BankConnectionService Service(
		StoCashDbContext dbContext,
		TimeProvider timeProvider,
		FakeBankFeed feed,
		BankingOptions? options = null
	) =>
		new(
			dbContext,
			feed,
			Protector,
			timeProvider,
			Options.Create(options ?? new BankingOptions()),
			Options.Create(new OAuthOptions { RedirectBaseUrl = "https://sto.cash" })
		);
}
