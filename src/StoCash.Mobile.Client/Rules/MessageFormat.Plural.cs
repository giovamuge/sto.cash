using System.Globalization;
using System.Runtime.CompilerServices;

namespace StoCash.Mobile.Client.Rules;

/// <summary>"{count, plural, one {…} other {…}}", with "#" for the number.</summary>
internal static partial class MessageFormat
{
	private static void Plural(
		ref DefaultInterpolatedStringHandler output,
		ReadOnlySpan<char> argument,
		int comma,
		object? value
	)
	{
		// "count, plural, one {…} other {…}"
		var count = value is null ? 0 : Convert.ToInt64(value, CultureInfo.InvariantCulture);
		var second = argument[(comma + 1)..].IndexOf(',');
		var branches = second < 0 ? argument : argument[(comma + second + 2)..];

		if (
			!(count == 1 && TryBranch(branches, "one {", out var chosen))
			&& !TryBranch(branches, "other {", out chosen)
		)
		{
			return;
		}

		while (!chosen.IsEmpty)
		{
			var hash = chosen.IndexOf('#');
			if (hash < 0)
			{
				output.AppendFormatted(chosen);
				break;
			}

			output.AppendFormatted(chosen[..hash]);
			output.AppendFormatted(count);
			chosen = chosen[(hash + 1)..];
		}
	}

	/// <param name="opening">The selector with its brace: "one {" or "other {".</param>
	private static bool TryBranch(
		ReadOnlySpan<char> branches,
		string opening,
		out ReadOnlySpan<char> branch
	)
	{
		branch = default;
		var at = branches.IndexOf(opening, StringComparison.Ordinal);
		if (at < 0)
		{
			return false;
		}

		var open = at + opening.Length - 1;
		var close = MatchingBrace(branches, open);
		if (close < 0)
		{
			return false;
		}

		branch = branches[(open + 1)..close];
		return true;
	}
}
