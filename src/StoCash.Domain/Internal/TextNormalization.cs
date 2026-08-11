namespace StoCash.Domain.Internal;

/// <summary>
/// Trimming rules shared by the configuration-carrying entities: a blank
/// value always means "not set" rather than an empty string, so callers never
/// have to distinguish null from "" or "   " later.
/// </summary>
internal static class TextNormalization
{
	/// <summary>Trimmed value, or null when the input is blank.</summary>
	internal static string? TrimToNull(string? value)
	{
		var trimmed = value?.Trim();
		return string.IsNullOrEmpty(trimmed) ? null : trimmed;
	}

	/// <summary>
	/// Trims every entry and drops the blank ones, preserving order. Returns a
	/// pre-sized list so the common case allocates exactly once.
	/// </summary>
	internal static IReadOnlyList<string> TrimAndDropBlanks(IReadOnlyList<string>? values)
	{
		if (values is null || values.Count == 0)
		{
			return [];
		}

		var normalized = new List<string>(values.Count);
		foreach (var value in values)
		{
			var trimmed = value.Trim();
			if (trimmed.Length > 0)
			{
				normalized.Add(trimmed);
			}
		}

		return normalized;
	}
}
