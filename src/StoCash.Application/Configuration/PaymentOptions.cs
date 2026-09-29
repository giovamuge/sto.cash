namespace StoCash.Application.Configuration;

public sealed class PaymentOptions
{
	public const string SectionName = "Payments";

	/// <summary>
	/// How long a request without a due date stays payable. A link is sent
	/// over chat and paid when someone gets round to it, so a day was a trap:
	/// the payer opened an expired page the next morning.
	/// </summary>
	public TimeSpan Expiration { get; set; } = TimeSpan.FromDays(30);

	/// <summary>
	/// How far back a pending payment's CreatedAt may be for it to still be
	/// considered a fallback-match candidate (IBAN or amount+currency) when
	/// a notification carries no token.
	/// </summary>
	/// <remarks>
	/// Aligned with <see cref="Expiration"/>: a request paid on day five with
	/// no reference is the normal case, not an edge. Candidates are ranked and
	/// an ambiguous match goes to review, so a wider window costs at most a
	/// manual confirmation. A payment with a due date stays a candidate for its
	/// whole life regardless — it is expected to be paid later, by definition.
	/// </remarks>
	public TimeSpan FallbackMatchWindow { get; set; } = TimeSpan.FromDays(30);

	/// <summary>
	/// How long past its due date a request stays payable. Reminders run in
	/// this window, and a payment that arrives late is still recognised.
	/// </summary>
	public TimeSpan OverdueGrace { get; set; } = TimeSpan.FromDays(30);
}
