namespace StoCash.Mobile.Client.Rules;

/// <summary>What someone pasted, read as a way to be paid.</summary>
/// <param name="Value">The IBAN normalised, or the handle alone.</param>
/// <param name="Valid">For an IBAN, whether its check digits hold; always true otherwise.</param>
public sealed record DetectedPayout(PayoutKind Kind, string Value, bool Valid);

/// <summary>
/// The fastest form is the one that asks nothing: people already have their
/// IBAN or their paypal.me link on the clipboard, so one field accepts either
/// and picks the method. Recognition is by shape for an IBAN and by host for a
/// link — never by a host merely containing the name, so paypal.me.evil.tld is
/// not PayPal. Anything else is left undecided rather than guessed. Same rules
/// as the web console's lib/payouts/detect.ts.
/// </summary>
public static class PayoutInput
{
	private static readonly (string Host, PayoutKind Kind)[] Hosts =
	[
		("paypal.me", PayoutKind.PayPal),
		("paypal.com", PayoutKind.PayPal),
		("revolut.me", PayoutKind.Revolut),
		("revolut.com", PayoutKind.Revolut),
		("satispay.com", PayoutKind.Satispay),
	];

	private static readonly HashSet<string> PathPrefixes = new(StringComparer.OrdinalIgnoreCase)
	{
		"app",
		"pay",
		"paypalme",
	};

	public static DetectedPayout? Detect(string? input)
	{
		var text = (input ?? string.Empty).Trim();
		if (text.Length == 0)
		{
			return null;
		}

		if (IbanText.LooksLikeIban(text))
		{
			return new DetectedPayout(
				PayoutKind.Bank,
				IbanText.Normalize(text),
				IbanText.IsValid(text)
			);
		}

		if (
			text.Contains(' ', StringComparison.Ordinal)
			|| !text.Contains('.', StringComparison.Ordinal)
		)
		{
			return null;
		}

		var candidate = text.StartsWith("http", StringComparison.OrdinalIgnoreCase)
			? text
			: $"https://{text}";
		if (!Uri.TryCreate(candidate, UriKind.Absolute, out var uri))
		{
			return null;
		}

		var host = uri.Host.ToLowerInvariant();
		foreach (var (known, kind) in Hosts)
		{
			if (host == known || host.EndsWith($".{known}", StringComparison.Ordinal))
			{
				return HandleFromPath(uri.AbsolutePath) is { } handle
					? new DetectedPayout(kind, handle, true)
					: null;
			}
		}

		return null;
	}

	/// <summary>A bare name, an @name, or the link — reduced to the handle.</summary>
	public static string HandleFrom(string input)
	{
		var detected = Detect(input);
		return detected is { Kind: not PayoutKind.Bank }
			? detected.Value
			: input.Trim().TrimStart('@');
	}

	private static string? HandleFromPath(string path)
	{
		foreach (var raw in path.Split('/', StringSplitOptions.RemoveEmptyEntries))
		{
			var segment = Uri.UnescapeDataString(raw).TrimStart('@');
			if (segment.Length > 0 && !PathPrefixes.Contains(segment))
			{
				return segment;
			}
		}
		return null;
	}
}
