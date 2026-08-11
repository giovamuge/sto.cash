using StoCash.Domain.Notifications;

namespace StoCash.Application.NotificationSources;

/// <summary>
/// Which configured source an incoming message belongs to, together with that
/// source's extraction templates. Both are what a parser needs to specialize
/// its extraction; neither is required, and "no match" is a normal result.
/// </summary>
public readonly record struct NotificationSourceMatch(
	NotificationSource? Source,
	IReadOnlyList<ExtractionTemplate> Templates
)
{
	public static NotificationSourceMatch None { get; } = new(null, []);
}
