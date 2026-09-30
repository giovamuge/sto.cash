using System.Collections.Frozen;
using System.Text.Json;

namespace StoCash.Mobile.Client.Rules;

/// <summary>The bank an IBAN belongs to, and — when known — the domain it writes from.</summary>
public sealed record KnownBank(string Name, string? SenderPattern);

/// <summary>
/// Names the bank from the IBAN itself, like the web console's from-iban.ts.
///
/// The register is web/lib/banks/abi.json, compiled in as a resource rather
/// than copied: one file, so the console and the phone cannot recognise
/// different banks. The curated entries win over it — they carry the sender
/// domain detection needs, and the names people actually recognise.
///
/// Read with a Utf8JsonReader into a frozen dictionary on first use: no
/// reflection, so it stays AOT-safe, and the ~400 entries cost one lookup
/// table for the process's lifetime.
/// </summary>
public static class BankDirectory
{
	private static readonly FrozenDictionary<string, KnownBank> Curated = new Dictionary<
		string,
		KnownBank
	>
	{
		["03069"] = new("Intesa Sanpaolo", "@intesasanpaolo.com"),
		["02008"] = new("UniCredit", "@unicredit.it"),
		["03015"] = new("FinecoBank", "@finecobank.com"),
		["07601"] = new("Poste Italiane — BancoPosta", "@poste.it"),
		["05034"] = new("Banco BPM", null),
		["01005"] = new("BNL — BNP Paribas", null),
		["03268"] = new("Banca Sella", null),
	}.ToFrozenDictionary();

	private static readonly Lazy<FrozenDictionary<string, string>> Register = new(LoadRegister);

	/// <summary>Null when the IBAN is not Italian, not well formed, or the code is unknown.</summary>
	public static KnownBank? FromIban(string iban)
	{
		var normalized = IbanText.Normalize(iban);
		if (
			!IbanText.LooksLikeIban(normalized)
			|| !normalized.StartsWith("IT", StringComparison.Ordinal)
		)
		{
			return null;
		}

		// IT kk C AAAAA BBBBB ccc… — check digits, CIN, then the ABI code.
		var code = normalized.Substring(5, 5);
		if (Curated.TryGetValue(code, out var curated))
		{
			return curated;
		}

		return Register.Value.TryGetValue(code, out var name) ? new KnownBank(name, null) : null;
	}

	private static FrozenDictionary<string, string> LoadRegister()
	{
		using var stream =
			typeof(BankDirectory).Assembly.GetManifestResourceStream(
				"StoCash.Mobile.Client.abi.json"
			) ?? throw new InvalidOperationException("The ABI register is not embedded.");
		using var memory = new MemoryStream();
		stream.CopyTo(memory);

		var reader = new Utf8JsonReader(memory.GetBuffer().AsSpan(0, (int)memory.Length));
		var entries = new Dictionary<string, string>(StringComparer.Ordinal);
		string? key = null;

		while (reader.Read())
		{
			if (reader.TokenType == JsonTokenType.PropertyName)
			{
				key = reader.GetString();
			}
			else if (reader.TokenType == JsonTokenType.String && key is not null)
			{
				entries[key] = reader.GetString() ?? string.Empty;
				key = null;
			}
		}

		return entries.ToFrozenDictionary(StringComparer.Ordinal);
	}
}
