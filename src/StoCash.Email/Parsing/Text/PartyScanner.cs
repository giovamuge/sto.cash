using System.Text.RegularExpressions;

namespace StoCash.Email.Parsing.Text;

/// <summary>Who the notification names on each side of the movement.</summary>
internal readonly record struct Parties(string? Sender, string? Recipient, bool Labelled);

/// <summary>
/// Pulls the counterparty out by the words that introduce it — "Ordinante:",
/// "disposto da", "a favore di" — rather than by trying to recognise a name.
/// Names are the one thing in a notification with no shape of their own, so a
/// cue is the only reliable handle; what the cue means (payer or payee) is
/// then fixed by which pattern matched, not by guessing from the name.
///
/// A capture containing a digit is discarded: at that point the cue has almost
/// certainly led to an account number rather than a person.
/// </summary>
internal static partial class PartyScanner
{
	public static Parties Scan(string text)
	{
		var labelledSender = FirstName(SenderLabelRegex(), text);
		var labelledRecipient = FirstName(RecipientLabelRegex(), text);

		return new Parties(
			labelledSender ?? FirstName(SenderInlineRegex(), text),
			labelledRecipient ?? FirstName(RecipientInlineRegex(), text),
			labelledSender is not null || labelledRecipient is not null
		);
	}

	private static string? FirstName(Regex regex, string text)
	{
		foreach (Match match in regex.Matches(text))
		{
			var name = match.Groups["name"].Value.Trim().TrimEnd('.', ',', ';', ':', '-');
			if (name.Length is < 2 or > 70 || name.Any(char.IsDigit))
			{
				continue;
			}

			return name;
		}

		return null;
	}

	[GeneratedRegex(
		@"(?:ordinante|mittente|pagante|debitore|controparte|from|sender|payer)\s*:\s*"
			+ @"(?<name>[^\r\n]{2,70})",
		RegexOptions.IgnoreCase
	)]
	private static partial Regex SenderLabelRegex();

	[GeneratedRegex(
		@"(?:beneficiario|destinatario|accreditato a|a favore di|to|recipient|beneficiary|payee)"
			+ @"\s*:\s*(?<name>[^\r\n]{2,70})",
		RegexOptions.IgnoreCase
	)]
	private static partial Regex RecipientLabelRegex();

	[GeneratedRegex(
		@"\b(?:da(?:\s+parte\s+di)?|from|by)\s+(?<name>\p{Lu}[\p{L}'’\-]+(?:\s+\p{Lu}[\p{L}'’\-]+)"
			+ @"{0,3})"
	)]
	private static partial Regex SenderInlineRegex();

	[GeneratedRegex(
		@"\b(?:a\s+favore\s+di|in\s+favore\s+di|beneficiario)\s+(?<name>\p{Lu}[\p{L}'’\-]+"
			+ @"(?:\s+\p{Lu}[\p{L}'’\-]+){0,3})"
	)]
	private static partial Regex RecipientInlineRegex();
}
