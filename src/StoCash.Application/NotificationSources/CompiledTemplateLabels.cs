namespace StoCash.Application.NotificationSources;

/// <summary>
/// Labels derived from one ExtractionTemplate. A struct: it is only the
/// compiler's return value, pooled into <see cref="ExtractionLabels"/> at once.
/// </summary>
public readonly record struct CompiledTemplateLabels(
	string? AmountLabel,
	string? IbanLabel,
	string? TokenLabel,
	string? DebtorLabel
);
