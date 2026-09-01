namespace StoCash.Email.Parsing.Semantic;

/// <summary>
/// An L2-normalized bag-of-features vector held as two parallel arrays sorted
/// by feature id. Sorted arrays rather than a dictionary because the only
/// operation that matters here is similarity against many prototypes: a
/// merge-join over two sorted runs is a linear scan of contiguous memory,
/// with no hashing and no allocation per comparison.
///
/// Both operands are unit vectors, so cosine similarity is the dot product.
/// </summary>
internal readonly struct SparseVector
{
	private readonly int[] _indices;
	private readonly float[] _values;

	private SparseVector(int[] indices, float[] values)
	{
		_indices = indices;
		_values = values;
	}

	public static SparseVector Empty { get; } = new([], []);

	public bool IsEmpty => _indices is null || _indices.Length == 0;

	/// <summary>
	/// Freezes an accumulated feature map into a normalized vector. An empty
	/// map — every feature was out of vocabulary — yields the empty vector,
	/// which is similar to nothing, which is the honest answer.
	/// </summary>
	public static SparseVector Normalize(Dictionary<int, float> features)
	{
		if (features.Count == 0)
		{
			return Empty;
		}

		var indices = new int[features.Count];
		var values = new float[features.Count];
		var position = 0;
		foreach (var (index, value) in features)
		{
			indices[position] = index;
			values[position] = value;
			position++;
		}

		Array.Sort(indices, values);

		double sumOfSquares = 0;
		for (var index = 0; index < values.Length; index++)
		{
			sumOfSquares += values[index] * values[index];
		}

		if (sumOfSquares <= 0)
		{
			return Empty;
		}

		var scale = (float)(1 / Math.Sqrt(sumOfSquares));
		for (var index = 0; index < values.Length; index++)
		{
			values[index] *= scale;
		}

		return new SparseVector(indices, values);
	}

	public double Similarity(in SparseVector other)
	{
		if (IsEmpty || other.IsEmpty)
		{
			return 0;
		}

		double dot = 0;
		var left = 0;
		var right = 0;
		while (left < _indices.Length && right < other._indices.Length)
		{
			var difference = _indices[left] - other._indices[right];
			if (difference == 0)
			{
				dot += _values[left] * other._values[right];
				left++;
				right++;
			}
			else if (difference < 0)
			{
				left++;
			}
			else
			{
				right++;
			}
		}

		return dot;
	}
}
