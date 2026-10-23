using StoCash.Domain.Payments;
using StoCash.Domain.Payouts;

namespace StoCash.Mobile.Client.Rules;

/// <summary>
/// An IBAN as typed on a phone: spaces and dashes stripped, grouped in fours
/// for reading, and checked with the same mod-97 the API applies — the
/// domain's own code, so the phone and the server cannot disagree about
/// which IBAN is valid.
/// </summary>
public static class IbanText
{
	public static string Normalize(string value) =>
		value
			.Replace(" ", "", StringComparison.Ordinal)
			.Replace("-", "", StringComparison.Ordinal)
			.ToUpperInvariant();

	public static bool LooksLikeIban(string value) => Iban.IsWellFormed(Normalize(value));

	public static bool IsValid(string value)
	{
		var normalized = Normalize(value);
		return Iban.IsWellFormed(normalized) && IbanChecksum.IsValid(normalized);
	}

	/// <summary>Groups of four: "IT60 X054 2811 …".</summary>
	public static string Format(string value)
	{
		var normalized = Normalize(value);
		var groups = new List<string>((normalized.Length + 3) / 4);
		for (var index = 0; index < normalized.Length; index += 4)
		{
			groups.Add(normalized.Substring(index, Math.Min(4, normalized.Length - index)));
		}
		return string.Join(' ', groups);
	}
}
