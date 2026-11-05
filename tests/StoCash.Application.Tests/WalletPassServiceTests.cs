using System.IO.Compression;
using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using Microsoft.Extensions.Options;
using StoCash.Application.Mailboxes;
using StoCash.Application.Payouts;
using StoCash.Application.Wallet;

namespace StoCash.Application.Tests;

/// <summary>
/// The pass as Wallet checks it: every file listed in the manifest with its
/// SHA-1, the manifest signed (detached) by the pass certificate with the
/// intermediate carried along, and the account's own code in the barcode.
/// The certificates are made here — a root standing in for Apple's WWDR and a
/// pass certificate it issued — and go through the same configuration path
/// as real ones.
/// </summary>
public class WalletPassServiceTests : IDisposable
{
	private static readonly Guid Owner = Guid.NewGuid();
	private readonly SqliteTestDatabase _database = new();
	private readonly FakeTimeProvider _time = new(
		new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
	);

	public void Dispose() => _database.Dispose();

	private WalletPassService Service(WalletOptions options)
	{
		var wrapped = Options.Create(options);
		return new WalletPassService(
			_database.Context,
			new PassSigner(wrapped, TimeProvider.System),
			wrapped
		);
	}

	private Task<PayoutAccount> BankAsync(Guid owner) =>
		new PayoutAccountService(
			_database.Context,
			_time,
			new MailboxRemovalService(_database.Context)
		).CreateAsync(
			owner,
			"Intesa",
			new PayoutDetails(Iban: "IT60X0542811101000000123456", HolderName: "Anna Rossi")
		);

	[Fact]
	public async Task Without_a_certificate_there_is_no_pass()
	{
		var account = await BankAsync(Owner);

		var outcome = await Service(new WalletOptions()).CreateAsync(Owner, account.Id);

		Assert.Equal(WalletPassStatus.Unavailable, outcome.Status);
	}

	[Fact]
	public async Task Someone_elses_account_answers_like_a_missing_one()
	{
		var account = await BankAsync(Guid.NewGuid());

		var outcome = await Service(TestWalletCertificates.Configured())
			.CreateAsync(Owner, account.Id);

		Assert.Equal(WalletPassStatus.NotFound, outcome.Status);
	}

	[Fact]
	public async Task The_pass_is_signed_listed_and_carries_the_accounts_code()
	{
		var account = await BankAsync(Owner);

		var outcome = await Service(TestWalletCertificates.Configured())
			.CreateAsync(Owner, account.Id);

		Assert.Equal(WalletPassStatus.Created, outcome.Status);
		using var zip = new ZipArchive(new MemoryStream(outcome.Pass!));
		var files = zip.Entries.ToDictionary(entry => entry.FullName, Read);

		var manifest = JsonDocument.Parse(files["manifest.json"]).RootElement;
		foreach (
			var (name, bytes) in files.Where(file =>
				file.Key is not ("manifest.json" or "signature")
			)
		)
		{
			Assert.Equal(
				Convert.ToHexStringLower(SHA1.HashData(bytes)),
				manifest.GetProperty(name).GetString()
			);
		}
		Assert.Contains("icon@3x.png", files.Keys);
		Assert.Contains("it.lproj/pass.strings", files.Keys);

		var signature = new SignedCms(new ContentInfo(files["manifest.json"]), detached: true);
		signature.Decode(files["signature"]);
		signature.CheckSignature(verifySignatureOnly: true);
		Assert.Equal(2, signature.Certificates.Count);

		var pass = JsonDocument.Parse(files["pass.json"]).RootElement;
		Assert.Equal("pass.cash.sto.test", pass.GetProperty("passTypeIdentifier").GetString());
		Assert.Equal(
			PayoutCode.For(account),
			pass.GetProperty("barcodes")[0].GetProperty("message").GetString()
		);
		Assert.True(pass.TryGetProperty("generic", out _));
	}

	private static byte[] Read(ZipArchiveEntry entry)
	{
		using var stream = entry.Open();
		using var copy = new MemoryStream();
		stream.CopyTo(copy);
		return copy.ToArray();
	}
}
