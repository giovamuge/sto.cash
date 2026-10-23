namespace StoCash.Application.Collections;

/// <param name="Issued">Instalments created from schedules.</param>
/// <param name="Sent">Emails that went out and were recorded.</param>
/// <param name="Failed">Emails the sender refused; retried on the next run.</param>
public sealed record CollectionOutcome(int Issued, int Sent, int Failed);
