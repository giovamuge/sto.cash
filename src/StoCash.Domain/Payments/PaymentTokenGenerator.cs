using StoCash.Domain.Internal;

namespace StoCash.Domain.Payments;

/// <summary>
/// Generates payment tokens as plain alphanumeric strings (no punctuation),
/// so they survive being typed into a bank transfer reference/causale field —
/// many providers strip or reject special characters there, and some never
/// echo the reference back into their notification at all.
///
/// The token is opaque: it encodes no user id, payment id or personal data.
/// </summary>
public static class PaymentTokenGenerator
{
	private const string Prefix = "PAY";
	private const int RandomLength = 8;

	public static string Generate() => SecureCodeGenerator.Generate(Prefix, RandomLength);
}
