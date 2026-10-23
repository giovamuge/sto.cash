using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StoCash.Application.Configuration;
using StoCash.Domain.Payouts;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.Wallet;

/// <summary>What asking for an account's pass came to.</summary>
public enum WalletPassStatus
{
	Created,
	NotFound,
	Unavailable,
	NoCode,
}

public sealed record WalletPassOutcome(WalletPassStatus Status, byte[]? Pass = null);

/// <summary>
/// An owner's payout account as an Apple Wallet pass. Someone else's account
/// answers like one that does not exist; an account with nothing to scan (an
/// IBAN with no holder) has no pass; with no certificate configured there are
/// no passes at all.
/// </summary>
public sealed class WalletPassService(
	StoCashDbContext dbContext,
	PassSigner signer,
	IOptions<WalletOptions> options
)
{
	private static readonly string[] Images =
	[
		"icon.png",
		"icon@2x.png",
		"icon@3x.png",
		"logo.png",
		"logo@2x.png",
		"logo@3x.png",
	];

	public bool IsAvailable => signer.IsAvailable;

	public async Task<WalletPassOutcome> CreateAsync(
		Guid ownerUserId,
		Guid accountId,
		CancellationToken cancellationToken = default
	)
	{
		if (!signer.IsAvailable)
		{
			return new(WalletPassStatus.Unavailable);
		}

		var account = await dbContext.PayoutAccounts.SingleOrDefaultAsync(
			candidate => candidate.Id == accountId && candidate.OwnerUserId == ownerUserId,
			cancellationToken
		);
		if (account is null)
		{
			return new(WalletPassStatus.NotFound);
		}

		if (PayoutCode.For(account) is not { } code)
		{
			return new(WalletPassStatus.NoCode);
		}

		var files = new Dictionary<string, byte[]>
		{
			["pass.json"] = AccountPass.Json(account, code, options.Value),
			["it.lproj/pass.strings"] = PassPackage.Strings(AccountPass.Italian),
			["en.lproj/pass.strings"] = PassPackage.Strings(AccountPass.English),
		};
		foreach (var image in Images)
		{
			files[image] = Asset(image);
		}

		return new(WalletPassStatus.Created, PassPackage.Build(files, signer.Sign));
	}

	private static byte[] Asset(string name)
	{
		using var stream =
			typeof(WalletPassService).Assembly.GetManifestResourceStream($"StoCash.Wallet.{name}")
			?? throw new InvalidOperationException($"The pass image {name} is not embedded.");
		using var copy = new MemoryStream();
		stream.CopyTo(copy);
		return copy.ToArray();
	}
}
