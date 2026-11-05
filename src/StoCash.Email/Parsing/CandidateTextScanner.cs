using System.Text.RegularExpressions;
using StoCash.Application.Messaging;
using StoCash.Email.Parsing.Text;

namespace StoCash.Email.Parsing;

/// <summary>
/// Decides which texts of a message are worth searching, and in what order:
/// body, then subject, then each PDF attachment's extracted text.
///
/// Some fields are looked for in the winning text only (they belong to the
/// same statement as the token), while IBAN and debtor are searched across
/// every text independently — unlike the causale, they typically appear only
/// in an attached contabile even when the amount is in the body.
///
/// Each text is read up to <see cref="TextBounds.MaxChars"/>.
/// </summary>
internal static class CandidateTextScanner
{
	internal static List<string> Collect(EmailMessage message)
	{
		var texts = new List<string>(2 + message.AttachmentTexts.Count)
		{
			TextBounds.Clip(message.Body),
		};

		if (!string.IsNullOrEmpty(message.Subject))
		{
			texts.Add(TextBounds.Clip(message.Subject));
		}

		for (var index = 0; index < message.AttachmentTexts.Count; index++)
		{
			texts.Add(TextBounds.Clip(message.AttachmentTexts[index]));
		}

		return texts;
	}

	/// <summary>
	/// First captured value of <paramref name="groupName"/> across all texts,
	/// or null when no text matches.
	/// </summary>
	internal static string? FindFirst(
		IReadOnlyList<string> texts,
		IReadOnlyList<string> labels,
		string groupName,
		Func<string, IReadOnlyList<string>, Match> matcher
	)
	{
		for (var index = 0; index < texts.Count; index++)
		{
			var match = matcher(texts[index], labels);
			if (match.Success)
			{
				return match.Groups[groupName].Value.Trim();
			}
		}

		return null;
	}
}
