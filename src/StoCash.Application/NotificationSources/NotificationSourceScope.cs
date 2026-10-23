using StoCash.Domain.Mailboxes;
using StoCash.Domain.Notifications;

namespace StoCash.Application.NotificationSources;

/// <summary>
/// Everything one ingestion cycle needs to answer "whose message is this, and
/// which of their sources could have sent it?", loaded once rather than
/// queried per message.
///
/// The scoping is the security fix. Matching a sender across every owner's
/// sources meant two customers of the same bank collided: whoever registered
/// "@intesasanpaolo.com" first was credited with every forwarded Intesa
/// notification, no matter who forwarded it. The ingest address picks the
/// account first, and only that account's sources are then considered.
/// </summary>
public sealed class NotificationSourceScope
{
	private readonly Dictionary<string, ConnectedMailbox> _byLocalPart;
	private readonly IReadOnlyList<NotificationSource> _sources;
	private readonly string? _ingestDomain;

	/// <param name="ingestDomain">
	/// The catch-all every ingest address sits on, or null in SelfHosted mode,
	/// where there is no forwarding hop to attribute.
	/// </param>
	internal NotificationSourceScope(
		IReadOnlyList<ConnectedMailbox> mailboxes,
		IReadOnlyList<NotificationSource> sources,
		string? ingestDomain
	)
	{
		_sources = sources;
		_ingestDomain = ingestDomain;
		_byLocalPart = new Dictionary<string, ConnectedMailbox>(
			mailboxes.Count,
			StringComparer.OrdinalIgnoreCase
		);

		foreach (var mailbox in mailboxes)
		{
			if (mailbox.IngestLocalPart.Length > 0)
			{
				_byLocalPart[mailbox.IngestLocalPart] = mailbox;
			}
		}
	}

	/// <summary>
	/// Every source this cycle knows about, across every account. Used only to
	/// narrow what the mail server returns — never to decide whose a message
	/// is, which stays with <see cref="Attribute"/>.
	/// </summary>
	public IReadOnlyList<NotificationSource> AllSources => _sources;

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
		if (resolution.Status != IngestAddressStatus.Resolved)
		{
			return MessageAttribution.Unattributable;
		}

		if (!_byLocalPart.TryGetValue(resolution.LocalPart, out var mailbox))
		{
			return MessageAttribution.Unattributable;
		}

		var scoped = new List<NotificationSource>();
		foreach (var source in _sources)
		{
			if (source.ConnectedMailboxId == mailbox.Id)
			{
				scoped.Add(source);
			}
		}

		return new MessageAttribution(
			MessageAttributionStatus.Attributed,
			mailbox.OwnerUserId,
			mailbox.Id,
			scoped
		);
	}
}
