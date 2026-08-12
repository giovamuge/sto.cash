using System.Text;

namespace StoCash.Identity;

/// <summary>
/// Builds an escaped query string.
///
/// Hand-written rather than taken from ASP.NET Core because this assembly has
/// no reason to reference the web framework: it makes outbound HTTP calls and
/// is used by a background-capable layer, so pulling in the shared framework
/// for one string helper would be the wrong trade.
/// </summary>
internal static class QueryString
{
	internal static string Append(string url, IReadOnlyDictionary<string, string?> parameters)
	{
		var builder = new StringBuilder(url);
		var first = !url.Contains('?', StringComparison.Ordinal);

		foreach (var (key, value) in parameters)
		{
			if (value is null)
			{
				continue;
			}

			builder.Append(first ? '?' : '&');
			builder.Append(Uri.EscapeDataString(key));
			builder.Append('=');
			builder.Append(Uri.EscapeDataString(value));
			first = false;
		}

		return builder.ToString();
	}
}
