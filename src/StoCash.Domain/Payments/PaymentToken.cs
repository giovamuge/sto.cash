namespace StoCash.Domain.Payments;

/// <summary>
/// The canonical form of a payment token. Tokens are stored dash-free and
/// upper case, but displayed as PAY-X7K29Q4M and retyped by people, so
/// anything that compares a token it was handed against storage — the
/// notification parser, the public payment page — normalizes it here first.
/// </summary>
public static class PaymentToken
{
	public static string Normalize(string token) =>
		token.Replace("-", "", StringComparison.Ordinal).Trim().ToUpperInvariant();
}
