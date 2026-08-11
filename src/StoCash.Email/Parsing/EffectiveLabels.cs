using StoCash.Application.NotificationSources;
using StoCash.Domain.Notifications;

namespace StoCash.Email.Parsing;

/// <summary>
/// The label candidates in effect for one Parse call, pooled per field.
///
/// Labels from every configured ExtractionTemplate come first (in creation
/// order), then the source's own single label. Pooling all templates — rather
/// than trying to pick "the one right template" for an incoming message —
/// means a source with several notification variants matches whichever
/// variant actually arrived.
/// </summary>
internal readonly record struct EffectiveLabels(
	IReadOnlyList<string> AmountLabels,
	IReadOnlyList<string> IbanLabels,
	IReadOnlyList<string> TokenLabels,
	IReadOnlyList<string> DebtorLabels
)
{
	private static readonly string[] None = [];

	public static EffectiveLabels Empty { get; } = new(None, None, None, None);

	public static EffectiveLabels Resolve(
		NotificationSource? source,
		IReadOnlyList<ExtractionTemplate>? templates
	)
	{
		var templateCount = templates?.Count ?? 0;
		if (templateCount == 0 && source is null)
		{
			return Empty;
		}

		var amountLabels = new List<string>(templateCount + 1);
		var ibanLabels = new List<string>(templateCount + 1);
		var tokenLabels = new List<string>(templateCount + 1);
		var debtorLabels = new List<string>(templateCount + 1);

		for (var index = 0; index < templateCount; index++)
		{
			var compiled = ExtractionTemplateCompiler.Compile(templates![index].BodyText);
			AddIfPresent(amountLabels, compiled.AmountLabel);
			AddIfPresent(ibanLabels, compiled.IbanLabel);
			AddIfPresent(tokenLabels, compiled.TokenLabel);
			AddIfPresent(debtorLabels, compiled.DebtorLabel);
		}

		AddIfPresent(amountLabels, source?.AmountLabel);
		AddIfPresent(ibanLabels, source?.IbanLabel);
		AddIfPresent(debtorLabels, source?.DebtorLabel);

		return new EffectiveLabels(amountLabels, ibanLabels, tokenLabels, debtorLabels);
	}

	private static void AddIfPresent(List<string> labels, string? label)
	{
		if (!string.IsNullOrEmpty(label))
		{
			labels.Add(label);
		}
	}
}
