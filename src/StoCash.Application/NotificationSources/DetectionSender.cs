namespace StoCash.Application.NotificationSources;

/// <summary>What a bank writes from, as the catalog describes it.</summary>
public sealed record DetectionSender(
	string DisplayName,
	string SenderPattern,
	IReadOnlyList<string>? ContentKeywords = null,
	string? AmountLabel = null,
	string? IbanLabel = null,
	string? DebtorLabel = null
);
