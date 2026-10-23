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
/// The same catalog as the web console's lib/banks/catalog.ts. Picking an entry
/// pre-fills the form and nothing more: every field stays editable, and what is
/// created is an ordinary source with no link back here, so a stale entry can
/// be corrected before saving rather than becoming a wrong record.
/// </summary>
public static class BankCatalog
{
	public static IReadOnlyList<CatalogBank> All { get; } =
	[
		new(
			"intesa-sanpaolo",
			"Intesa Sanpaolo",
			"@intesasanpaolo.com",
			["bonifico in entrata", "accredito"],
			"Importo"
		),
		new("unicredit", "UniCredit", "@unicredit.it", ["bonifico", "accredito"], "Importo"),
		new("fineco", "FinecoBank", "@finecobank.com", ["bonifico in entrata"], "Importo"),
		new(
			"poste-italiane",
			"Poste Italiane / BancoPosta",
			"@poste.it",
			["accredito", "bonifico"],
			"Importo"
		),
		new("revolut", "Revolut", "@revolut.com", ["received", "ricevuto"]),
		new("n26", "N26", "@n26.com", ["received", "ricevuto"]),
		new("paypal", "PayPal", "@paypal.it", ["hai ricevuto", "you received"]),
		new("satispay", "Satispay", "@satispay.com", ["ricevuto"]),
	];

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
