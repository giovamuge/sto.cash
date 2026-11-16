using System.Globalization;
using System.Runtime.CompilerServices;

namespace StoCash.Mobile.Client.Rules;

/// <summary>
/// Fills a catalogue template: "{name}" placeholders and
/// "{count, plural, one {…} other {…}}" with "#" for the number — the two ICU
/// forms the console's messages use, and nothing else.
///
/// It runs for every sentence a screen draws, so it works on spans of the
/// template and writes into one pooled buffer: the only string it allocates
/// is the one it returns. A placeholder nobody supplied is written back as it
/// was, the same visible failure the web has.
/// </summary>
internal static partial class MessageFormat
{
	public static string Apply(string template, ReadOnlySpan<(string Name, object Value)> values)
	{
		var output = new DefaultInterpolatedStringHandler(
			template.Length + 16,
			0,
			CultureInfo.CurrentCulture
		);
		var rest = template.AsSpan();

		while (!rest.IsEmpty)
		{
			var open = rest.IndexOf('{');
			if (open < 0)
			{
				output.AppendFormatted(rest);
				break;
			}

			output.AppendFormatted(rest[..open]);
			var close = MatchingBrace(rest, open);
			if (close < 0)
			{
				output.AppendFormatted(rest[open..]);
				break;
			}

			Resolve(ref output, rest[(open + 1)..close], values);
			rest = rest[(close + 1)..];
		}

		return output.ToStringAndClear();
	}

	private static void Resolve(
		ref DefaultInterpolatedStringHandler output,
		ReadOnlySpan<char> argument,
		ReadOnlySpan<(string Name, object Value)> values
	)
	{
		var comma = argument.IndexOf(',');
		var value = Find(values, (comma < 0 ? argument : argument[..comma]).Trim());

		if (comma < 0)
		{
			if (value is null)
			{
				output.AppendLiteral("{");
				output.AppendFormatted(argument);
				output.AppendLiteral("}");
			}
			else
			{
				output.AppendFormatted(value);
			}

			return;
		}

		Plural(ref output, argument, comma, value);
	}

	private static object? Find(
		ReadOnlySpan<(string Name, object Value)> values,
		ReadOnlySpan<char> name
	)
	{
		foreach (var (candidate, value) in values)
		{
			if (name.SequenceEqual(candidate))
			{
				return value;
			}
		}

		return null;
	}

	private static int MatchingBrace(ReadOnlySpan<char> text, int open)
	{
		var depth = 0;
		for (var index = open; index < text.Length; index++)
		{
			if (text[index] == '{')
			{
				depth++;
			}
			else if (text[index] == '}' && --depth == 0)
			{
				return index;
			}
		}

		return -1;
	}
}
