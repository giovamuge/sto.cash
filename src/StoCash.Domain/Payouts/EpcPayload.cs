using System.Globalization;
using System.Text;

namespace StoCash.Domain.Payouts;

/// <summary>
/// The payload of an EPC069-12 QR code — the "GiroCode" most European banking
/// apps read to pre-fill a SEPA credit transfer. The C# twin of the console's
/// web/lib/pay/epc.ts, tested with its cases, so the console's pay page, the
/// phone's account cards and a Wallet pass all print the same code.
///
/// What matters is the constraints, because a payload that breaks one is not
/// rejected by a banking app — it is scanned into a wrong transfer:
/// 331 bytes at most, counted as UTF-8; a 70-character name; 140 characters of
/// remittance information, which is where a payment token goes; an amount from
/// 0.01 to 999999999.99, or none at all, in which case the app asks the payer.
/// Invalid input gives null rather than a payload.
/// </summary>
public static class EpcPayload
{
	public const int MaxBytes = 331;
	private const int MaxName = 70;
	private const int MaxRemittance = 140;

	public static string? Build(
		string holderName,
		string iban,
		decimal? amount = null,
		string reference = "",
		string? bic = null
	)
	{
		var name = Truncate(holderName.Trim(), MaxName);
		var account = iban.Replace(" ", "", StringComparison.Ordinal).ToUpperInvariant();
		var remittance = Truncate(reference.Trim(), MaxRemittance);

		if (name.Length == 0 || account.Length == 0)
		{
			return null;
		}

		if (amount is { } value && (value <= 0 || value > 999_999_999.99m))
		{
			return null;
		}

		string[] lines =
		[
			"BCD", // service tag
			"002", // version 2 — BIC optional
			"1", // UTF-8
			"SCT", // SEPA Credit Transfer
			(bic ?? "").Trim().ToUpperInvariant(),
			name,
			account,
			amount is { } sum ? "EUR" + sum.ToString("0.00", CultureInfo.InvariantCulture) : "",
			"", // purpose code
			"", // structured reference — mutually exclusive with the next line
			remittance, // unstructured remittance information
			"", // beneficiary-to-originator note
		];

		var payload = string.Join('\n', lines);
		return Encoding.UTF8.GetByteCount(payload) > MaxBytes ? null : payload;
	}

	private static string Truncate(string text, int length) =>
		text.Length > length ? text[..length] : text;
}
