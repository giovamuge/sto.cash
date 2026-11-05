namespace StoCash.Api.Contracts;

/// <param name="ConnectedMailboxId">
/// The caller's mailbox the bank writes to. Its ingest address is what
/// attributes the bank's forwarded mail to the caller.
/// </param>
/// <param name="SenderPattern">
/// The bank's sender, from the client's catalog: a domain ("@bank.example")
/// or one whole address.
/// </param>
public sealed record EnableDetectionRequest(
	Guid ConnectedMailboxId,
	string DisplayName,
	string SenderPattern,
	IReadOnlyList<string>? ContentKeywords = null,
	string? AmountLabel = null,
	string? IbanLabel = null,
	string? DebtorLabel = null
);
