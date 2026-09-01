namespace StoCash.Email.Parsing.Semantic;

/// <summary>
/// Turns text into the vector the classifier compares: the n-gram features of
/// <see cref="NGramFeatures"/>, weighted by inverse document frequency learned
/// from the prototype corpus at construction.
///
/// Fitting on the classifier's own prototypes is what makes the weights mean
/// something: they measure what distinguishes these labels from each other,
/// rather than what is common in Italian.
///
/// Features absent from the corpus are dropped rather than kept at a default
/// weight. They can only ever contribute zero to a similarity, so keeping them
/// would inflate the vector's norm and quietly depress every score in
/// proportion to how much unrelated prose surrounded the candidate.
/// </summary>
internal sealed class NGramVectorizer
{
	private readonly Dictionary<int, float> _inverseDocumentFrequency;

	private NGramVectorizer(Dictionary<int, float> inverseDocumentFrequency)
	{
		_inverseDocumentFrequency = inverseDocumentFrequency;
	}

	public static NGramVectorizer Fit(IReadOnlyList<string> corpus)
	{
		var documentFrequency = new Dictionary<int, int>();
		var features = new Dictionary<int, float>();

		foreach (var document in corpus)
		{
			features.Clear();
			NGramFeatures.Collect(TextCanonicalizer.Canonicalize(document), 1f, features);
			foreach (var feature in features.Keys)
			{
				documentFrequency[feature] = documentFrequency.GetValueOrDefault(feature) + 1;
			}
		}

		var weights = new Dictionary<int, float>(documentFrequency.Count);
		foreach (var (feature, frequency) in documentFrequency)
		{
			weights[feature] = 1f + (float)Math.Log((corpus.Count + 1.0) / (frequency + 1.0));
		}

		return new NGramVectorizer(weights);
	}

	public SparseVector Encode(string text) => Encode(text, string.Empty, 0f);

	/// <summary>
	/// Encodes a candidate's two context sides at once. The secondary side is
	/// scaled down rather than dropped: what precedes a number names it
	/// ("commissione di ..."), what follows it usually only continues the
	/// sentence, so the two must not carry the same authority.
	/// </summary>
	public SparseVector Encode(string primary, string secondary, float secondaryWeight)
	{
		var counts = new Dictionary<int, float>();
		NGramFeatures.Collect(TextCanonicalizer.Canonicalize(primary), 1f, counts);

		if (secondaryWeight > 0 && secondary.Length > 0)
		{
			NGramFeatures.Collect(
				TextCanonicalizer.Canonicalize(secondary),
				secondaryWeight,
				counts
			);
		}

		var weighted = new Dictionary<int, float>(counts.Count);
		foreach (var (feature, count) in counts)
		{
			if (!_inverseDocumentFrequency.TryGetValue(feature, out var weight))
			{
				continue;
			}

			weighted[feature] = (float)(1 + Math.Log(count)) * weight;
		}

		return SparseVector.Normalize(weighted);
	}
}
