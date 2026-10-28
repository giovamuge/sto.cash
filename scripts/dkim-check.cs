#:package MimeKit@4.17.0
// MimeKit pulls 10.0.0 transitively, which has published advisories; this is
// the patch the rest of the repository resolves.
#:package System.Security.Cryptography.Pkcs@10.0.14
// A throwaway measuring tool: its versions are pinned above, and a lock file
// would land in scripts/ for every script that ever gets one.
#:property RestorePackagesWithLockFile=false

// Task 0 (docs/TASKS.md): does a bank's DKIM signature survive Gmail
// forwarding, and does Google add an ARC chain worth trusting?
//
//   dotnet run scripts/dkim-check.cs -- path/to/*.eml
//
// For every message: each DKIM-Signature with its signing domain and whether
// it still verifies, the ARC chain's verdict, and what Google recorded in
// ARC-Authentication-Results when the message first reached Gmail. Public keys
// are fetched live with `dig`, so run it soon after capturing: banks rotate
// selectors, and a key that has gone makes a good signature look broken.
//
// A measuring tool, not part of the product. Nothing here is read by
// StoCash; Task 6 builds the real check from what this shows.

using System.Diagnostics;
using MimeKit;
using MimeKit.Cryptography;

if (args.Length == 0)
{
	Console.Error.WriteLine("usage: dotnet run scripts/dkim-check.cs -- <file.eml> [...]");
	return 2;
}

var locator = new DigKeyLocator();
var dkim = new DkimVerifier(locator);
dkim.Enable(DkimSignatureAlgorithm.RsaSha1);
var arc = new ArcVerifier(locator);
arc.Enable(DkimSignatureAlgorithm.RsaSha1);

foreach (var path in args)
{
	var message = await MimeMessage.LoadAsync(path);
	var from = message.From.Mailboxes.FirstOrDefault()?.Address ?? "(none)";
	Console.WriteLine($"\n== {Path.GetFileName(path)}");
	Console.WriteLine($"   From:    {from}");
	Console.WriteLine($"   Subject: {message.Subject}");

	var signatures = message.Headers.Where(h => h.Id == HeaderId.DkimSignature).ToList();
	if (signatures.Count == 0)
	{
		Console.WriteLine("   DKIM:    no signature at all");
	}

	foreach (var header in signatures)
	{
		var tags = Tags(header.Value);
		string verdict;
		try
		{
			verdict = await dkim.VerifyAsync(message, header) ? "PASS" : "FAIL";
		}
		catch (Exception ex)
		{
			verdict = $"ERROR ({ex.GetType().Name}: {ex.Message})";
		}

		Console.WriteLine(
			$"   DKIM:    d={tags.GetValueOrDefault("d")} s={tags.GetValueOrDefault("s")} -> {verdict}"
		);
	}

	try
	{
		var chain = await arc.VerifyAsync(message);
		Console.WriteLine($"   ARC:     chain {chain.Chain}");
	}
	catch (Exception ex)
	{
		Console.WriteLine($"   ARC:     ERROR ({ex.GetType().Name}: {ex.Message})");
	}

	// What the first ARC sealer (Google, for a Gmail forward) saw on arrival:
	// the bank's own DKIM verdict before any hop could have altered it.
	foreach (
		var header in message
			.Headers.Where(h => h.Id == HeaderId.ArcAuthenticationResults)
			.OrderBy(h => Tags(h.Value).GetValueOrDefault("i"))
	)
	{
		Console.WriteLine($"   ARC-AR:  {Collapse(header.Value)}");
	}
}

return 0;

static Dictionary<string, string> Tags(string value) =>
	value
		.Split(';')
		.Select(part => part.Split('=', 2))
		.Where(pair => pair.Length == 2)
		.GroupBy(pair => pair[0].Trim(), StringComparer.OrdinalIgnoreCase)
		.ToDictionary(g => g.Key, g => Collapse(g.First()[1]), StringComparer.OrdinalIgnoreCase);

static string Collapse(string value) => string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

sealed class DigKeyLocator : DkimPublicKeyLocatorBase
{
	private readonly Dictionary<string, string> _cache = [];

	public override Org.BouncyCastle.Crypto.AsymmetricKeyParameter LocatePublicKey(
		string methods,
		string domain,
		string selector,
		CancellationToken cancellationToken = default
	) => GetPublicKey(Txt($"{selector}._domainkey.{domain}"));

	public override Task<Org.BouncyCastle.Crypto.AsymmetricKeyParameter> LocatePublicKeyAsync(
		string methods,
		string domain,
		string selector,
		CancellationToken cancellationToken = default
	) => Task.FromResult(LocatePublicKey(methods, domain, selector, cancellationToken));

	private string Txt(string name)
	{
		if (_cache.TryGetValue(name, out var cached))
		{
			return cached;
		}

		using var dig = Process.Start(
			new ProcessStartInfo("dig", ["+short", "TXT", name]) { RedirectStandardOutput = true }
		)!;
		var output = dig.StandardOutput.ReadToEnd();
		dig.WaitForExit();

		// A long key arrives as several quoted strings, possibly on several
		// lines: the record is their concatenation.
		var record = string.Concat(
			output.Split('"').Where((_, index) => index % 2 == 1)
		);
		if (record.Length == 0)
		{
			throw new InvalidOperationException($"no TXT record at {name}");
		}

		return _cache[name] = record;
	}
}
