using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace StoCash.Application.Banking;

/// <summary>
/// What identifies one credit across reads: the bank's own entry id when it
/// gives one, otherwise everything the credit says. Two credits identical in
/// every field on one day are told apart by their order in the read.
/// </summary>
internal static class BankCreditFingerprint
{
	public static IEnumerable<(BankCredit Credit, string Fingerprint)> Of(
		IEnumerable<BankCredit> credits
	)
	{
		var occurrences = new Dictionary<string, int>(StringComparer.Ordinal);
		foreach (var credit in credits)
		{
			var key = string.Join(
				'\u001f',
				credit.BookingDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
				credit.Amount.ToString(CultureInfo.InvariantCulture),
				credit.Currency,
				credit.TransactionId ?? string.Empty,
				credit.TransactionId is null ? credit.DebtorIban ?? string.Empty : string.Empty,
				credit.TransactionId is null ? credit.Debtor ?? string.Empty : string.Empty,
				credit.TransactionId is null ? credit.Reference ?? string.Empty : string.Empty
			);
			var occurrence = occurrences[key] = occurrences.GetValueOrDefault(key) + 1;
			yield return (
				credit,
				Convert.ToHexStringLower(
					SHA256.HashData(Encoding.UTF8.GetBytes($"{key}\u001f{occurrence}"))
				)
			);
		}
	}
}
