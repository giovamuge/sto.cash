using System.Text;

namespace StoCash.Domain.Webhooks;

/// <summary>
/// Shape and placeholder handling for a payment's callback URL.
///
/// This type covers syntax only. Whether a syntactically valid URL is one
/// StoCash is willing to *reach* is a network-policy question that depends on
/// the deployment, and lives in the application layer.
/// </summary>
public static class WebhookUrl
{
	public static string Normalize(string url, string parameterName)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(url, parameterName);

		if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out var parsed))
		{
			throw new ArgumentException($"'{url}' is not an absolute URL.", parameterName);
		}

		if (parsed.Scheme != Uri.UriSchemeHttps && parsed.Scheme != Uri.UriSchemeHttp)
		{
			throw new ArgumentException($"'{url}' must be an http or https URL.", parameterName);
		}

		return url.Trim();
	}

	/// <summary>
	/// Replaces <c>{name}</c> placeholders with their values, percent-encoding
	/// each one.
	///
	/// Encoding is not cosmetic: a value dropped in raw could carry an
	/// <c>&amp;</c> and inject an extra query parameter the receiver never
	/// expected, which is parameter smuggling against the integrator's own
	/// endpoint.
	///
	/// An unknown placeholder is left exactly as written rather than blanked,
	/// so a typo shows up in the receiver's logs as <c>{tokne}</c> instead of
	/// silently arriving empty.
	/// </summary>
	public static string Expand(string url, IReadOnlyDictionary<string, string?> values)
	{
		if (url.IndexOf('{', StringComparison.Ordinal) < 0)
		{
			return url;
		}

		var result = new StringBuilder(url.Length + 32);
		var index = 0;

		while (index < url.Length)
		{
			var open = url.IndexOf('{', index);
			if (open < 0)
			{
				result.Append(url, index, url.Length - index);
				break;
			}

			var close = url.IndexOf('}', open);
			if (close < 0)
			{
				result.Append(url, index, url.Length - index);
				break;
			}

			result.Append(url, index, open - index);

			var name = url[(open + 1)..close];
			if (values.TryGetValue(name, out var value))
			{
				result.Append(Uri.EscapeDataString(value ?? string.Empty));
			}
			else
			{
				result.Append(url, open, close - open + 1);
			}

			index = close + 1;
		}

		return result.ToString();
	}
}
