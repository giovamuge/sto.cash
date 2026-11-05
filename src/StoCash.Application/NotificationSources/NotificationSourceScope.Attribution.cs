using StoCash.Application.Mailboxes;
using StoCash.Domain.Mailboxes;

namespace StoCash.Application.NotificationSources;

// Whose message this is: the delivery address picks the mailbox, and only
// that mailbox's sources are then in scope.
public sealed partial class NotificationSourceScope
{
	/// <summary>
	/// The verdict for a message delivered to this address. Never read from
	/// anything inside the message itself.
	/// </summary>
	public MessageAttribution Attribute(string? deliveredTo)
	{
		if (_ingestDomain is not { Length: > 0 } domain)
		{
			return new MessageAttribution(
				MessageAttributionStatus.NotRequired,
				null,
				null,
				_sources
			);
		}

		if (deliveredTo is null)
		{
			return MessageAttribution.Unattributable;
		}

		var resolution = IngestAddress.Resolve(deliveredTo, domain);
		if (
			resolution.Status != IngestAddressStatus.Resolved
			|| !_byLocalPart.TryGetValue(resolution.LocalPart, out var mailbox)
		)
		{
			return MessageAttribution.Unattributable;
		}

		return new MessageAttribution(
			MessageAttributionStatus.Attributed,
			mailbox.OwnerUserId,
			mailbox.Id,
			_sourcesByMailbox.TryGetValue(mailbox.Id, out var scoped) ? scoped : NoSources
		);
	}
}
