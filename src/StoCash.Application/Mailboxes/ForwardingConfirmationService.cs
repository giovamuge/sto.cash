using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using StoCash.Application.Messaging;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.Mailboxes;

/// <summary>
/// Intercepts the confirmation Google mails to a forwarding destination before
/// it will forward anything there, and stores its code on the mailbox that
/// received it.
///
/// Gmail's forwarding-address verification cannot be bypassed: the filter's
/// forwardTo action does nothing until the destination has been confirmed
/// through Gmail's own flow. With one shared ingest address the code was
/// unattributable, which is why that onboarding step could never complete. Per
/// mailbox, the message arrives on exactly one address and StoCash can show
/// the code to the right person.
///
/// It runs before source matching and its messages never reach reconciliation:
/// this is Google talking about a mailbox, not a bank talking about money.
/// </summary>
public sealed partial class ForwardingConfirmationService(
	StoCashDbContext dbContext,
	TimeProvider timeProvider,
	ILogger<ForwardingConfirmationService> logger
)
{
	/// <summary>The sender Google uses for the whole forwarding flow.</summary>
	private const string Sender = "forwarding-noreply@google.com";

	/// <summary>
	/// Returns whether the message was one of these, so the caller stops
	/// treating it as a possible notification either way.
	/// </summary>
	public async Task<bool> TryHandleAsync(
		EmailMessage message,
		Guid? connectedMailboxId,
		CancellationToken cancellationToken = default
	)
	{
		if (!message.From.EndsWith(Sender, StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}

		if (!TryReadCode(message, out var code))
		{
			logger.LogWarning("A Google forwarding message carried no recognizable code");
			return true;
		}

		if (connectedMailboxId is not { } mailboxId)
		{
			logger.LogWarning("A Google forwarding confirmation arrived unattributed");
			return true;
		}

		var mailbox = await dbContext.ConnectedMailboxes.SingleOrDefaultAsync(
			candidate => candidate.Id == mailboxId,
			cancellationToken
		);

		if (
			mailbox is not null
			&& mailbox.TryRecordForwardingConfirmation(
				code,
				ReadUrl(message),
				timeProvider.GetUtcNow()
			)
		)
		{
			await dbContext.SaveChangesAsync(cancellationToken);
			logger.LogInformation(
				"Recorded Google's forwarding confirmation for mailbox {MailboxId}",
				mailboxId
			);
		}

		return true;
	}

	/// <summary>
	/// The subject carries it as "(#123456789)" and the body as a labelled
	/// line; the subject is tried first because it survives every localisation
	/// of the body text.
	/// </summary>
	private static bool TryReadCode(EmailMessage message, out string code)
	{
		var subject = SubjectCodeRegex().Match(message.Subject ?? string.Empty);
		if (subject.Success)
		{
			code = subject.Groups[1].Value;
			return true;
		}

		var body = BodyCodeRegex().Match(message.Body);
		code = body.Success ? body.Groups[1].Value : string.Empty;

		return body.Success;
	}

	private static string? ReadUrl(EmailMessage message)
	{
		var match = ConfirmationUrlRegex().Match(message.Body);
		return match.Success ? match.Value : null;
	}

	[GeneratedRegex(@"\(#(\d{6,12})\)")]
	private static partial Regex SubjectCodeRegex();

	/// <summary>
	/// Bounded on both sides: the body is attacker-reachable text, and an
	/// unbounded gap between the label and the digits is how a pattern like
	/// this becomes a denial of service.
	/// </summary>
	[GeneratedRegex(@"(?i:confirmation code)[^\d]{0,40}(\d{6,12})")]
	private static partial Regex BodyCodeRegex();

	[GeneratedRegex(@"https://mail(?:-settings)?\.google\.com/[^\s""'<>]{1,512}")]
	private static partial Regex ConfirmationUrlRegex();
}
