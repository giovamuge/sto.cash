namespace StoCash.Application.NotificationSources;

/// <summary>
/// Labels derived from one ExtractionTemplate. A struct: templates are
/// compiled on every parse and the container itself never needs to outlive
/// the call.
/// </summary>
public readonly record struct CompiledTemplateLabels(
	string? AmountLabel,
	string? IbanLabel,
	string? TokenLabel,
	string? DebtorLabel
);
