namespace StoCash.Email.Parsing.Semantic;

/// <summary>
/// The feature extraction itself: word unigrams, word bigrams and character
/// 4-grams, accumulated into a raw count map.
///
/// Character n-grams are what make this generalize across wording:
/// "accredito", "accreditato" and "accreditati" share most of their 4-grams,
/// so a phrasing nobody wrote a pattern for still lands near the right
/// prototype. Word bigrams are what keep "saldo disponibile" distinct from
/// "importo disponibile". Character grams are weighted below word grams: they
/// are numerous and individually weak, and left at parity they drown the
/// evidence that actually distinguishes two labels.
/// </summary>
internal static class NGramFeatures
{
	private const int CharGramLength = 4;
	private const float CharGramWeight = 0.4f;

	public static void Collect(string canonical, float weight, Dictionary<int, float> counts)
	{
		var span = canonical.AsSpan();
		var previousStart = -1;
		var previousLength = 0;
		var start = 0;

		while (start <= span.Length)
		{
			var offset = span[start..].IndexOf(' ');
			var end = offset < 0 ? span.Length : start + offset;

			if (end > start)
			{
				var word = span[start..end];
				Add(counts, Hash('w', word), weight);
				if (previousStart >= 0)
				{
					var previous = span.Slice(previousStart, previousLength);
					Add(counts, Hash('b', previous, word), weight);
				}

				previousStart = start;
				previousLength = end - start;
			}

			start = end + 1;
		}

		for (var index = 0; index + CharGramLength <= span.Length; index++)
		{
			Add(counts, Hash('c', span.Slice(index, CharGramLength)), weight * CharGramWeight);
		}
	}

	private static void Add(Dictionary<int, float> counts, int feature, float weight) =>
		counts[feature] = counts.GetValueOrDefault(feature) + weight;

	/// <summary>
	/// FNV-1a, so feature ids stay identical between processes. Randomized
	/// string hashing would make two runs of the same corpus collide
	/// differently, which is exactly the kind of irreproducibility a parser
	/// asked to be deterministic must not have.
	/// </summary>
	private static int Hash(
		char kind,
		ReadOnlySpan<char> first,
		ReadOnlySpan<char> second = default
	)
	{
		unchecked
		{
			var hash = 2166136261u;
			hash = (hash ^ kind) * 16777619u;
			foreach (var character in first)
			{
				hash = (hash ^ character) * 16777619u;
			}

			if (second.Length > 0)
			{
				hash = (hash ^ ' ') * 16777619u;
				foreach (var character in second)
				{
					hash = (hash ^ character) * 16777619u;
				}
			}

			return (int)hash;
		}
	}
}
