using System.Globalization;
using System.Text;

namespace StoCash.Mobile.Client.Rules;

/// <summary>
/// Folds what the owner types into what a link name may contain — "Mario
/// Rossì" becomes "mario-rossi" — as they type, the same way the web does.
/// Whether the result is allowed (length, reserved routes) is the domain's
/// ProfileSlug and, finally, the API's call.
/// </summary>
public static class LinkSlug
{
	public static string From(string text)
	{
		var decomposed = text.Normalize(NormalizationForm.FormD);
		var builder = new StringBuilder(Math.Min(decomposed.Length, 32));
		var dash = false;

		foreach (var character in decomposed)
		{
			if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
			{
				continue;
			}

			var lower = char.ToLowerInvariant(character);
			if (char.IsAsciiLetterLower(lower) || char.IsAsciiDigit(lower))
			{
				builder.Append(lower);
				dash = false;
			}
			else if (builder.Length > 0 && !dash)
			{
				builder.Append('-');
				dash = true;
			}

			if (builder.Length == 32)
			{
				break;
			}
		}

		return builder.ToString().TrimEnd('-');
	}
}
