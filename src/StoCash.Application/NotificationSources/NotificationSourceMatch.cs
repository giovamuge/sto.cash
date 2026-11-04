using StoCash.Domain.Notifications;

namespace StoCash.Application.NotificationSources;

/// <summary>
/// Which configured source an incoming message belongs to, together with the
/// labels its extraction templates and the source itself give a parser. Both
/// are what a parser needs to specialize its extraction; neither is required,
/// and "no match" is a normal result.
/// </summary>
public sealed record NotificationSourceMatch(NotificationSource? Source, ExtractionLabels Labels)
{
	public static NotificationSourceMatch None { get; } = new(null, ExtractionLabels.Empty);

	/// <summary>A match built from a source and its templates, compiled now.</summary>
	public static NotificationSourceMatch Of(
		NotificationSource? source,
		IReadOnlyList<ExtractionTemplate>? templates = null
	) => new(source, ExtractionLabels.Pool(source, templates ?? []));
}
