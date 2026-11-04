using StoCash.Domain.Notifications;

namespace StoCash.Application.NotificationSources;

/// <summary>
/// The label candidates in effect for messages of one source, pooled per field.
///
/// Labels from every configured ExtractionTemplate come first (in creation
/// order), then the source's own single label. Pooling all templates — rather
/// than trying to pick "the one right template" for an incoming message —
/// means a source with several notification variants matches whichever
/// variant actually arrived.
///
/// Built once per source per ingestion cycle (<see cref="NotificationSourceScope.MatchFor"/>),
/// not once per message: compiling a template is work the next message of the
/// same source would only repeat.
/// </summary>
public sealed record ExtractionLabels(
	IReadOnlyList<string> AmountLabels,
	IReadOnlyList<string> IbanLabels,
	IReadOnlyList<string> TokenLabels,
	IReadOnlyList<string> DebtorLabels
)
{
	private static readonly string[] None = [];

	public static ExtractionLabels Empty { get; } = new(None, None, None, None);

	/// <param name="templates">The source's templates, oldest first.</param>
	public static ExtractionLabels Pool(
		NotificationSource? source,
		IReadOnlyList<ExtractionTemplate> templates
	)
	{
		if (templates.Count == 0 && source is null)
		{
			return Empty;
		}

		var amountLabels = new List<string>(templates.Count + 1);
		var ibanLabels = new List<string>(templates.Count + 1);
		var tokenLabels = new List<string>(templates.Count + 1);
		var debtorLabels = new List<string>(templates.Count + 1);

		foreach (var template in templates)
		{
			var compiled = ExtractionTemplateCompiler.Compile(template.BodyText);
			AddIfPresent(amountLabels, compiled.AmountLabel);
			AddIfPresent(ibanLabels, compiled.IbanLabel);
			AddIfPresent(tokenLabels, compiled.TokenLabel);
			AddIfPresent(debtorLabels, compiled.DebtorLabel);
		}

		AddIfPresent(amountLabels, source?.AmountLabel);
		AddIfPresent(ibanLabels, source?.IbanLabel);
		AddIfPresent(debtorLabels, source?.DebtorLabel);

		return new ExtractionLabels(amountLabels, ibanLabels, tokenLabels, debtorLabels);
	}

	private static void AddIfPresent(List<string> labels, string? label)
	{
		if (!string.IsNullOrEmpty(label))
		{
			labels.Add(label);
		}
	}
}
