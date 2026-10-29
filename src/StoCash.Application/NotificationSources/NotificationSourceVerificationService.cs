using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using StoCash.Application.Messaging;
using StoCash.Domain.Notifications;
using StoCash.Infrastructure.Persistence;

namespace StoCash.Application.NotificationSources;

/// <summary>
/// Detects a NotificationSource verification probe among incoming messages,
/// before payment parsing runs. A probe is any message carrying a VRFY... code
/// — matching that pattern is enough to treat the message as ours and stop the
/// caller from also trying to parse it as a payment notification, regardless
/// of whether the code still matches a pending source (e.g. already verified,
/// or unknown).
///
/// The code lookup is scoped to the account the message was attributed to. A
/// probe that arrives on one customer's ingest address must not be able to
/// mark another customer's source Connected, however the code got into it.
/// </summary>
public sealed partial class NotificationSourceVerificationService(
	StoCashDbContext dbContext,
	TimeProvider timeProvider,
	ILogger<NotificationSourceVerificationService> logger
)
{
	/// <param name="ownerUserId">
	/// The account the ingest address attributed this message to, or null in
	/// SelfHosted mode where the operator owns the mailbox and there is only
	/// one set of sources to look in.
	/// </param>
	public async Task<bool> TryHandleAsync(
		EmailMessage message,
		Guid? ownerUserId = null,
		CancellationToken cancellationToken = default
	)
	{
		var match = CodeRegex().Match(message.Subject ?? string.Empty);
		if (!match.Success)
		{
			match = CodeRegex().Match(message.Body);
		}

		if (!match.Success)
		{
			return false;
		}

		var code = match.Value;
		var source = await dbContext.NotificationSources.SingleOrDefaultAsync(
			candidate =>
				candidate.VerificationCode == code
				&& (ownerUserId == null || candidate.OwnerUserId == ownerUserId),
			cancellationToken
		);

		if (source is null)
		{
			logger.LogWarning(
				"Received a verification probe with a code {Code} that no source of the "
					+ "attributed account claims",
				code
			);
			return true;
		}

		var now = timeProvider.GetUtcNow();
		if (source.TryVerify(code, now))
		{
			await ConnectMailboxAsync(source.ConnectedMailboxId, now, cancellationToken);
			await dbContext.SaveChangesAsync(cancellationToken);
			logger.LogInformation(
				"Notification source {Id} ({DisplayName}) verified",
				source.Id,
				source.DisplayName
			);
		}

		return true;
	}

	/// <summary>
	/// The probe crossed the mailbox's forwarding and the marker half of its
	/// filter, which every bank on that mailbox shares: the mailbox is
	/// connected, and so is every bank on it still waiting.
	/// </summary>
	private async Task ConnectMailboxAsync(
		Guid mailboxId,
		DateTimeOffset now,
		CancellationToken cancellationToken
	)
	{
		var mailbox = await dbContext.ConnectedMailboxes.SingleOrDefaultAsync(
			candidate => candidate.Id == mailboxId,
			cancellationToken
		);
		mailbox?.MarkConnected(now);

		var waiting = await dbContext
			.NotificationSources.Where(candidate =>
				candidate.ConnectedMailboxId == mailboxId
				&& candidate.State == EmailConnectionState.Pending
			)
			.ToListAsync(cancellationToken);
		foreach (var sibling in waiting)
		{
			sibling.TryVerify(sibling.VerificationCode, now);
		}
	}

	/// <summary>
	/// Records the first message from a source's own sender. An update by id
	/// rather than a tracked change: the source may come from a scope loaded
	/// by another context, and only the first arrival may win.
	/// </summary>
	public Task RecordArrivalAsync(Guid sourceId, CancellationToken cancellationToken = default)
	{
		var now = timeProvider.GetUtcNow();

		return dbContext
			.NotificationSources.Where(source =>
				source.Id == sourceId && source.FirstNotificationAt == null
			)
			.ExecuteUpdateAsync(
				setters => setters.SetProperty(source => source.FirstNotificationAt, now),
				cancellationToken
			);
	}

	[GeneratedRegex(@"VRFY[0-9A-HJKMNPQRSTVWXYZ]{8}")]
	private static partial Regex CodeRegex();
}
