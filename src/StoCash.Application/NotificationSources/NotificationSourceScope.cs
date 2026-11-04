using StoCash.Domain.Mailboxes;
using StoCash.Domain.Notifications;

namespace StoCash.Application.NotificationSources;

/// <summary>
/// Everything one ingestion cycle needs to answer "whose message is this, and
/// which of their sources could have sent it?", loaded once rather than
/// queried per message: the mailboxes, their sources and the sources'
/// templates, read-only. What a message costs is a dictionary lookup, however
/// many accounts the instance has.
///
/// The scoping is the security fix. Matching a sender across every owner's
/// sources meant two customers of the same bank collided: whoever registered
/// "@intesasanpaolo.com" first was credited with every forwarded Intesa
/// notification, no matter who forwarded it. The ingest address picks the
/// account first, and only that account's sources are then considered.
///
/// A scope belongs to one cycle and one reader: it remembers, unlocked, what it
/// has compiled and recorded.
/// </summary>
public sealed class NotificationSourceScope
{
	private static readonly IReadOnlyList<NotificationSource> NoSources = [];

	private readonly Dictionary<string, ConnectedMailbox> _byLocalPart;
	private readonly Dictionary<Guid, List<NotificationSource>> _sourcesByMailbox;
	private readonly Dictionary<Guid, List<ExtractionTemplate>> _templatesBySource;
	private readonly Dictionary<Guid, NotificationSourceMatch> _matches = [];
	private readonly HashSet<Guid> _arrivalsRecorded = [];
	private readonly IReadOnlyList<NotificationSource> _sources;
	private readonly string? _ingestDomain;

	/// <param name="templates">Every source's templates, oldest first.</param>
	/// <param name="ingestDomain">
	/// The catch-all every ingest address sits on, or null in SelfHosted mode,
	/// where there is no forwarding hop to attribute.
	/// </param>
	internal NotificationSourceScope(
		IReadOnlyList<ConnectedMailbox> mailboxes,
		IReadOnlyList<NotificationSource> sources,
		IReadOnlyList<ExtractionTemplate> templates,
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

		_sourcesByMailbox = GroupBy(sources, source => source.ConnectedMailboxId);
		_templatesBySource = GroupBy(templates, template => template.NotificationSourceId);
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

	/// <summary>
	/// The source and the labels to read its messages with, compiled the first
	/// time the source is asked for and shared by every message after.
	/// </summary>
	public NotificationSourceMatch MatchFor(NotificationSource? source)
	{
		if (source is null)
		{
			return NotificationSourceMatch.None;
		}

		if (!_matches.TryGetValue(source.Id, out var match))
		{
			_templatesBySource.TryGetValue(source.Id, out var templates);
			match = NotificationSourceMatch.Of(source, templates);
			_matches[source.Id] = match;
		}

		return match;
	}

	/// <summary>
	/// Whether this message has to tell the database its source has heard from
	/// its bank: not when it already has, and only once per cycle when not.
	/// </summary>
	public bool ArrivalNeedsRecording(NotificationSource source) =>
		source.FirstNotificationAt is null && _arrivalsRecorded.Add(source.Id);

	private static Dictionary<Guid, List<T>> GroupBy<T>(IReadOnlyList<T> items, Func<T, Guid> key)
	{
		var groups = new Dictionary<Guid, List<T>>();
		foreach (var item in items)
		{
			if (!groups.TryGetValue(key(item), out var group))
			{
				group = [];
				groups[key(item)] = group;
			}

			group.Add(item);
		}

		return groups;
	}
}
