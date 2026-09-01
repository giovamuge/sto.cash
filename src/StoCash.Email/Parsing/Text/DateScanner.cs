using System.Text.RegularExpressions;

namespace StoCash.Email.Parsing.Text;

/// <summary>One date as written, and where it was written.</summary>
internal readonly record struct DateCandidate(DateTimeOffset Value, int Start, int End);

/// <summary>
/// Finds every date in a text — numeric, ISO and spelled-out, with or without
/// a time. Which one belongs to the movement is decided from context
/// afterwards, the same way amounts are: an execution date, a value date and a
/// deadline are indistinguishable as text.
///
/// Ambiguous numeric dates are read day-first. That is the European
/// convention, it is what the Italian and English-language notifications this
/// serves actually use, and a component out of range settles it either way.
/// </summary>
internal static partial class DateScanner
{
	public static List<DateCandidate> Scan(string text)
	{
		var candidates = new List<DateCandidate>();

		foreach (Match match in NumericRegex().Matches(text))
		{
			var first = int.Parse(match.Groups["a"].Value);
			var second = int.Parse(match.Groups["b"].Value);
			var dayFirst = first > 12 || second <= 12;
			Add(candidates, match, dayFirst ? first : second, dayFirst ? second : first);
		}

		foreach (Match match in IsoRegex().Matches(text))
		{
			Add(
				candidates,
				match,
				int.Parse(match.Groups["d"].Value),
				int.Parse(match.Groups["m"].Value)
			);
		}

		foreach (Match match in TextualRegex().Matches(text))
		{
			var month = MonthNumber(match.Groups["mn"].Value);
			if (month > 0)
			{
				Add(candidates, match, int.Parse(match.Groups["d"].Value), month);
			}
		}

		candidates.Sort(static (left, right) => left.Start.CompareTo(right.Start));
		return candidates;
	}

	private static void Add(List<DateCandidate> candidates, Match match, int day, int month)
	{
		var year = int.Parse(match.Groups["y"].Value);
		if (year < 100)
		{
			year += year < 70 ? 2000 : 1900;
		}

		var hour = ParseOrZero(match.Groups["h"]);
		var minute = ParseOrZero(match.Groups["mi"]);
		var second = ParseOrZero(match.Groups["sec"]);

		if (month is < 1 or > 12 || day < 1 || day > DateTime.DaysInMonth(year, month))
		{
			return;
		}

		if (hour > 23 || minute > 59 || second > 59)
		{
			return;
		}

		candidates.Add(
			new DateCandidate(
				new DateTimeOffset(year, month, day, hour, minute, second, TimeSpan.Zero),
				match.Index,
				match.Index + match.Length
			)
		);
	}

	private static int ParseOrZero(Group group) => group.Success ? int.Parse(group.Value) : 0;

	private static int MonthNumber(string name) =>
		name.Length < 3
			? 0
			: name[..3].ToLowerInvariant() switch
			{
				"gen" or "jan" => 1,
				"feb" => 2,
				"mar" => 3,
				"apr" => 4,
				"mag" or "may" => 5,
				"giu" or "jun" => 6,
				"lug" or "jul" => 7,
				"ago" or "aug" => 8,
				"set" or "sep" => 9,
				"ott" or "oct" => 10,
				"nov" => 11,
				"dic" or "dec" => 12,
				_ => 0,
			};

	private const string Time =
		@"(?:[\s,]+(?:alle\s+|ore\s+|at\s+|h\s*)?(?<h>\d{1,2}):(?<mi>\d{2})(?::(?<sec>\d{2}))?)?";

	[GeneratedRegex(
		@"(?<!\d)(?<a>\d{1,2})[/\.\-](?<b>\d{1,2})[/\.\-](?<y>\d{2}|\d{4})(?!\d)" + Time,
		RegexOptions.IgnoreCase
	)]
	private static partial Regex NumericRegex();

	[GeneratedRegex(@"(?<!\d)(?<y>\d{4})-(?<m>\d{1,2})-(?<d>\d{1,2})(?!\d)" + Time)]
	private static partial Regex IsoRegex();

	[GeneratedRegex(
		@"(?<!\w)(?<d>\d{1,2})(?:°)?\s+(?<mn>gennaio|febbraio|marzo|aprile|maggio|giugno|luglio"
			+ @"|agosto|settembre|ottobre|novembre|dicembre|january|february|march|april|may|june"
			+ @"|july|august|september|october|november|december)\.?\s+(?<y>\d{4})"
			+ Time,
		RegexOptions.IgnoreCase
	)]
	private static partial Regex TextualRegex();
}
