namespace StoCash.Email.Parsing.Semantic;

/// <summary>
/// Nearest-prototype classification: every label is represented by a handful
/// of real phrasings, and a text is assigned the label of the single closest
/// one.
///
/// Nearest neighbour rather than a class centroid because these classes are
/// genuinely multi-modal — "accredito ricevuto" and "bonifico in entrata" mean
/// the same thing while sharing almost no words, and averaging them produces a
/// centroid that is close to neither.
///
/// The vectorizer is fitted on this classifier's own prototypes, so its
/// document frequencies measure what actually distinguishes these labels from
/// each other rather than what is common in Italian.
///
/// Labels are reduced to dense indices at training time, so classifying never
/// compares two <typeparamref name="TLabel"/> values and never reaches for
/// EqualityComparer&lt;T&gt;. That keeps the hot path to array reads and
/// arithmetic — no generic comparer to devirtualize, nothing a Native AOT
/// compiler has to reason about beyond the three closed instantiations this
/// type has.
/// </summary>
internal sealed class PrototypeClassifier<TLabel>
	where TLabel : struct, Enum
{
	private readonly NGramVectorizer _vectorizer;
	private readonly TLabel[] _labels;
	private readonly int[] _prototypeLabel;
	private readonly SparseVector[] _prototypes;

	private PrototypeClassifier(
		NGramVectorizer vectorizer,
		TLabel[] labels,
		int[] prototypeLabel,
		SparseVector[] prototypes
	)
	{
		_vectorizer = vectorizer;
		_labels = labels;
		_prototypeLabel = prototypeLabel;
		_prototypes = prototypes;
	}

	public static PrototypeClassifier<TLabel> Train(
		IReadOnlyList<(TLabel Label, string Phrase)> prototypes
	)
	{
		var corpus = new List<string>(prototypes.Count);
		foreach (var prototype in prototypes)
		{
			corpus.Add(prototype.Phrase);
		}

		var vectorizer = NGramVectorizer.Fit(corpus);

		var labels = new List<TLabel>();
		var prototypeLabel = new int[prototypes.Count];
		var vectors = new SparseVector[prototypes.Count];

		for (var index = 0; index < prototypes.Count; index++)
		{
			var label = prototypes[index].Label;
			var position = labels.IndexOf(label);
			if (position < 0)
			{
				position = labels.Count;
				labels.Add(label);
			}

			prototypeLabel[index] = position;
			vectors[index] = vectorizer.Encode(prototypes[index].Phrase);
		}

		return new PrototypeClassifier<TLabel>(vectorizer, [.. labels], prototypeLabel, vectors);
	}

	public Classification<TLabel> Classify(string text) =>
		Classify(_vectorizer.Encode(text, string.Empty, 0f));

	/// <summary>
	/// Classifies a candidate from its two context sides, the trailing one
	/// discounted by <paramref name="secondaryWeight"/>.
	/// </summary>
	public Classification<TLabel> Classify(
		string primary,
		string secondary,
		float secondaryWeight
	) => Classify(_vectorizer.Encode(primary, secondary, secondaryWeight));

	/// <summary>
	/// One pass over the prototypes, keeping the best score reached by each
	/// label. The winner and the runner-up then fall out of a walk over the
	/// labels instead of a second pass over every prototype, which halves the
	/// similarity computations.
	///
	/// The per-label buffer is stack-allocated: a label is a distinct value of
	/// an enum, so its count is fixed at compile time and is a handful.
	/// </summary>
	private Classification<TLabel> Classify(in SparseVector query)
	{
		if (query.IsEmpty)
		{
			return new Classification<TLabel>(default, 0, 0);
		}

		Span<double> perLabel = stackalloc double[_labels.Length];
		for (var index = 0; index < _prototypes.Length; index++)
		{
			var score = query.Similarity(_prototypes[index]);
			ref var best = ref perLabel[_prototypeLabel[index]];
			if (score > best)
			{
				best = score;
			}
		}

		var winner = -1;
		var winningScore = 0d;
		var runnerUp = 0d;

		for (var index = 0; index < perLabel.Length; index++)
		{
			if (perLabel[index] > winningScore)
			{
				runnerUp = winningScore;
				winningScore = perLabel[index];
				winner = index;
			}
			else if (perLabel[index] > runnerUp)
			{
				runnerUp = perLabel[index];
			}
		}

		return winner < 0
			? new Classification<TLabel>(default, 0, 0)
			: new Classification<TLabel>(_labels[winner], winningScore, winningScore - runnerUp);
	}
}
