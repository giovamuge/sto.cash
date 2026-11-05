using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using StoCash.Application.Messaging;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.Mailboxes;

/// <summary>
/// Intercepts the confirmation Google mails to a forwarding destination before
/// it will forward anything there, and stores its link (and code, when there
/// is one) on the mailbox that received it.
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
	public const string Sender = "forwarding-noreply@google.com";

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

		var code = ReadCode(message);
		var url = ReadUrl(message);
		if (code is null && url is null)
		{
			logger.LogWarning(
				"A Google forwarding message carried neither a confirmation link nor a code"
			);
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
			&& mailbox.TryRecordForwardingConfirmation(code, url, timeProvider.GetUtcNow())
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
	/// Google's older format: "(#123456789)" in the subject and a labelled
	/// line in the body. The current one has no code at all, only the link,
	/// so a missing code is normal rather than a sign of a foreign message.
	/// </summary>
	private static string? ReadCode(EmailMessage message)
	{
		var subject = SubjectCodeRegex().Match(message.Subject ?? string.Empty);
		if (subject.Success)
		{
			return subject.Groups[1].Value;
		}

		var body = BodyCodeRegex().Match(message.Body);
		return body.Success ? body.Groups[1].Value : null;
	}

	/// <summary>
	/// The first Google link is the confirmation; the cancel link, on the same
	/// host, comes after it in every version of the message seen so far.
	/// </summary>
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
