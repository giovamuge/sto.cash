namespace StoCash.Application.Security;

/// <summary>
/// Draws random codes until one is not taken. The codes are short enough to
/// collide in principle, so a draw is checked against the store; five misses
/// in a row means something is wrong with the generator, not bad luck.
/// </summary>
internal static class UniqueCode
{
	private const int MaxAttempts = 5;

	public static async Task<string> GenerateAsync(
		Func<string> generate,
		Func<string, CancellationToken, Task<bool>> exists,
		string what,
		CancellationToken cancellationToken
	)
	{
		for (var attempt = 0; attempt < MaxAttempts; attempt++)
		{
			var candidate = generate();
			if (!await exists(candidate, cancellationToken))
			{
				return candidate;
			}
		}

		throw new InvalidOperationException($"Failed to generate a unique {what}.");
	}
}
