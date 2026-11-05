using System.Text.Json;

namespace StoCash.Mobile.Client.Rules;

/// <summary>A starting point for connecting one bank's notifications.</summary>
/// <param name="SenderPattern">The domain it writes from — a whole domain, never truncated.</param>
public sealed record CatalogBank(
	string Id,
	string Name,
	string SenderPattern,
	IReadOnlyList<string> ContentKeywords,
	string? AmountLabel = null
);

/// <summary>
/// The console's bank catalog, which is the same file: web/lib/banks/catalog.json
/// is compiled in as a resource rather than copied, so the console and the
/// phone cannot offer different banks. Picking an entry pre-fills the form and
/// nothing more: every field stays editable, and what is created is an
/// ordinary source with no link back here, so a stale entry can be corrected
/// before saving rather than becoming a wrong record.
///
/// Read with a JsonDocument on first use — no reflection, so it stays AOT-safe.
/// </summary>
public static class BankCatalog
{
	private static readonly Lazy<IReadOnlyList<CatalogBank>> Entries = new(Load);

	public static IReadOnlyList<CatalogBank> All => Entries.Value;

	private static List<CatalogBank> Load()
	{
		using var stream =
			typeof(BankCatalog).Assembly.GetManifestResourceStream(
				"StoCash.Mobile.Client.bank-catalog.json"
			) ?? throw new InvalidOperationException("The bank catalog is not embedded.");
		using var document = JsonDocument.Parse(stream);

		return
		[
			.. document
				.RootElement.EnumerateArray()
				.Select(bank => new CatalogBank(
					bank.GetProperty("id").GetString()!,
					bank.GetProperty("name").GetString()!,
					bank.GetProperty("senderPattern").GetString()!,
					[
						.. bank.GetProperty("contentKeywords")
							.EnumerateArray()
							.Select(k => k.GetString()!),
					],
					bank.TryGetProperty("amountLabel", out var label) ? label.GetString() : null
				)),
		];
	}

	/// <summary>
	/// The entry whose mail reports on this account, when it can be told: from
	/// the IBAN's bank for a transfer account, from the service itself for a
	/// handle. Nothing is suggested without a reason — guessing the first bank
	/// in the list would read as a recommendation.
	/// </summary>
	public static CatalogBank? SuggestFor(Contracts.PayoutAccountResponse? account)
	{
		if (account is null)
		{
			return null;
		}

		var kind = PayoutKinds.Of(account);
		if (kind != PayoutKind.Bank)
		{
			var id = kind.ToString().ToLowerInvariant();
			return All.FirstOrDefault(bank => bank.Id == id);
		}

		var sender = account.Iban is { } iban ? BankDirectory.FromIban(iban)?.SenderPattern : null;
		return sender is null ? null : All.FirstOrDefault(bank => bank.SenderPattern == sender);
	}
}
