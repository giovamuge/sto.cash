namespace StoCash.Application.Configuration;

public sealed class PaymentOptions
{
	public const string SectionName = "Payments";

	public TimeSpan Expiration { get; set; } = TimeSpan.FromHours(24);

	/// <summary>
	/// How far back a pending payment's CreatedAt may be for it to still be
	/// considered a fallback-match candidate (IBAN or amount+currency) when
	/// a notification carries no token.
	/// </summary>
	public TimeSpan FallbackMatchWindow { get; set; } = TimeSpan.FromHours(48);
}
