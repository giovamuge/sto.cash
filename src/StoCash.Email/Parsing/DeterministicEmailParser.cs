using System.Globalization;
using StoCash.Application.Abstractions;
using StoCash.Application.Messaging;
using StoCash.Application.NotificationSources;
using StoCash.Domain.Notifications;
using StoCash.Domain.Payments;

namespace StoCash.Email.Parsing;

/// <summary>
/// Deterministic, regex-based parser for provider notification emails, e.g.:
///
///   Provider: TestBank
///   Amount: 42.50 EUR
///   Token: PAYX7K29Q4M
///
/// Candidate text is tried in order: body, subject, then each PDF attachment
/// text (e.g. a bank transfer receipt/"contabile") already extracted by the
/// receiver — some notifications never include the causale in the email body
/// at all, only in an attached receipt. The first text containing a token
/// wins, and amount/provider are looked up in that same text.
///
/// Some notifications never echo the causale/token anywhere at all. When that
/// happens, a second pass looks for the first candidate text carrying an
/// amount or an IBAN and returns a notification with a null Token —
/// reconciliation can still attempt a fallback match, it just can never trust
/// this notification to auto-confirm a specific payment by itself.
///
/// IBAN and debtor are scanned for across every candidate text independently
/// (not just the one that won token/amount) — unlike the causale, they
/// typically only appear in an attached PDF contabile even when the amount is
/// in the body, so tying them to the same winning text would miss them.
///
/// A source's DisplayName is used directly as the provider, since it is
/// already known to be right — more reliable than regexing a "Provider:" label
/// real notifications never actually contain.
///
/// No AI/LLM is involved. This parser only extracts a candidate notification;
/// it never decides that a payment is Paid.
/// </summary>
public sealed class DeterministicEmailParser : IEmailParser
{
	public PaymentNotification? Parse(EmailMessage message, NotificationSourceMatch? match = null)
	{
		var texts = CandidateTextScanner.Collect(message);
		var source = match?.Source;
		var labels = match?.Labels ?? ExtractionLabels.Empty;

		foreach (var text in texts)
		{
			var tokenMatch = EmailFieldMatcher.MatchToken(text, labels.TokenLabels);
			if (!tokenMatch.Success)
			{
				continue;
			}

			var token = PaymentToken.Normalize(tokenMatch.Groups["token"].Value);
			return Build(token, text, texts, source, labels, message.ReceivedAt);
		}

		foreach (var text in texts)
		{
			var hasAmount = EmailFieldMatcher.MatchAmount(text, labels.AmountLabels).Success;
			if (hasAmount || EmailFieldMatcher.MatchIban(text, labels.IbanLabels).Success)
			{
				return Build(null, text, texts, source, labels, message.ReceivedAt);
			}
		}

		return null;
	}

	private static PaymentNotification Build(
		string? token,
		string primaryText,
		IReadOnlyList<string> allTexts,
		NotificationSource? source,
		ExtractionLabels labels,
		DateTimeOffset receivedAt
	)
	{
		var provider = source?.DisplayName ?? MatchProvider(primaryText);

		decimal? amount = null;
		string? currency = null;
		var amountMatch = EmailFieldMatcher.MatchAmount(primaryText, labels.AmountLabels);

		// TryParse, not Parse: the pattern bounds the shape of what it captures
		// but not its length, so a message carrying a long enough run of digits
		// after an amount label overflows a decimal. Throwing here would fail
		// the whole ingestion cycle, and since the mailbox checkpoint only
		// advances past a message that was handled, that one message would be
		// re-read and re-thrown on every run from then on — one malformed mail
		// stopping every later one. An unreadable amount is simply no amount.
		if (
			amountMatch.Success
			&& decimal.TryParse(
				amountMatch.Groups["amount"].Value.Replace(',', '.'),
				NumberStyles.AllowDecimalPoint,
				CultureInfo.InvariantCulture,
				out var parsed
			)
		)
		{
			amount = parsed;
			currency = amountMatch.Groups["currency"].Value.ToUpperInvariant();
		}

		var iban = CandidateTextScanner.FindFirst(
			allTexts,
			labels.IbanLabels,
			"iban",
			EmailFieldMatcher.MatchIban
		);
		var debtor = CandidateTextScanner.FindFirst(
			allTexts,
			labels.DebtorLabels,
			"debtor",
			EmailFieldMatcher.MatchDebtor
		);

		return new PaymentNotification(provider, token, amount, currency, iban, debtor, receivedAt);
	}

	private static string? MatchProvider(string text)
	{
		var match = EmailFieldMatcher.MatchProvider(text);
		return match.Success ? match.Groups["provider"].Value : null;
	}
}
