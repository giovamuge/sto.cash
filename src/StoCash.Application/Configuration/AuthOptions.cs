namespace StoCash.Application.Configuration;

public sealed class AuthOptions
{
	public const string SectionName = "Auth";

	/// <summary>How long a session survives without being used.</summary>
	public TimeSpan SessionIdleLifetime { get; set; } = TimeSpan.FromDays(7);

	/// <summary>
	/// The ceiling sliding renewal cannot pass, so an actively used session
	/// still eventually requires signing in again.
	/// </summary>
	public TimeSpan SessionAbsoluteLifetime { get; set; } = TimeSpan.FromDays(30);

	public TimeSpan EmailVerificationLifetime { get; set; } = TimeSpan.FromHours(24);

	/// <summary>
	/// Shorter than a verification link on purpose: this one chooses the
	/// account's password, and it is asked for by someone who is waiting for it.
	/// </summary>
	public TimeSpan PasswordResetLifetime { get; set; } = TimeSpan.FromHours(1);

	/// <summary>
	/// How coarsely last-use is tracked for sessions and API keys. Without a
	/// floor, every authenticated request would also be a write; a few minutes
	/// is precise enough to spot an unused key and cheap enough to be free.
	/// </summary>
	public TimeSpan LastUsedResolution { get; set; } = TimeSpan.FromMinutes(5);

	/// <summary>
	/// Origin used to build links that are emailed to users. It must be the
	/// address they can actually reach, which is not something the application
	/// can infer from an inbound request behind a proxy.
	/// </summary>
	public string PublicBaseUrl { get; set; } = "https://sto.cash";
}
