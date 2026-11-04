using Microsoft.Extensions.Options;
using StoCash.Application.Abstractions;
using StoCash.Application.Configuration;
using StoCash.Application.Messaging;
using StoCash.Application.NotificationSources;
using StoCash.Domain.Notifications;
using StoCash.Email.Parsing.Text;

namespace StoCash.Email.Parsing;

/// <summary>
/// The parser the ingestion pipeline actually uses: the deterministic
/// extraction it always had, plus an interpretation of what the message says.
///
/// It composes <see cref="DeterministicEmailParser"/> rather than replacing
/// it. Configured labels and extraction templates are a user telling the
/// system where their bank puts things, and nothing inferred should overrule
/// that — the semantic pass fills the gaps that configuration was invented to
/// paper over, and cross-checks the one thing a label cannot check about
/// itself (see <see cref="NotificationMerge"/>).
///
/// HTML is flattened before either pass runs. Bank notifications are routinely
/// HTML-only, and both a label search and a context window are meaningless
/// against raw markup.
///
/// This remains deterministic and remains incapable of deciding that a payment
/// is Paid: it reports what it understood and how sure it is, and
/// reconciliation decides.
/// </summary>
public sealed class SemanticEmailParser(
	DeterministicEmailParser deterministic,
	TransactionInterpreter interpreter,
	IOptions<SemanticParsingOptions> options
) : IEmailParser
{
	public PaymentNotification? Parse(EmailMessage message, NotificationSourceMatch? match = null)
	{
		var flattened = Flatten(message);
		var extracted = deterministic.Parse(flattened, match);

		if (!options.Value.Enabled)
		{
			return extracted;
		}

		var interpretation = interpreter.Interpret(Join(flattened));
		return NotificationMerge.Combine(
			extracted,
			interpretation,
			match?.Source,
			message.ReceivedAt
		);
	}

	private static EmailMessage Flatten(EmailMessage message) =>
		message with
		{
			Subject = message.Subject is null
				? null
				: PlainTextExtractor.ToPlainText(TextBounds.Clip(message.Subject)),
			Body = PlainTextExtractor.ToPlainText(TextBounds.Clip(message.Body)),
			AttachmentTexts = [.. message.AttachmentTexts.Select(TextBounds.Clip)],
		};

	/// <summary>
	/// One text for the interpreter, subject first. Concatenating is safe here
	/// precisely because every judgement is made from a bounded window around a
	/// candidate: nothing can reach across the join, and it lets an IBAN in an
	/// attached contabile sit in the same reading as an amount in the body.
	/// </summary>
	private static string Join(EmailMessage message)
	{
		var parts = new List<string>(2 + message.AttachmentTexts.Count);
		if (!string.IsNullOrEmpty(message.Subject))
		{
			parts.Add(message.Subject);
		}

		parts.Add(message.Body);
		for (var index = 0; index < message.AttachmentTexts.Count; index++)
		{
			parts.Add(message.AttachmentTexts[index]);
		}

		return string.Join('\n', parts);
	}
}
