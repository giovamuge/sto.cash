using StoCash.Domain.Internal;

namespace StoCash.Domain.Notifications;

/// <summary>
/// Generates the one-time codes used to verify a NotificationSource's
/// forwarding filter — a probe email carries this code through the filter
/// and back to StoCash's own mailbox. Same alphabet/shape as
/// PaymentTokenGenerator, different prefix, so the two are never confused.
/// </summary>
public static class VerificationCodeGenerator
{
	private const string Prefix = "VRFY";
	private const int RandomLength = 8;

	public static string Generate() => SecureCodeGenerator.Generate(Prefix, RandomLength);
}
