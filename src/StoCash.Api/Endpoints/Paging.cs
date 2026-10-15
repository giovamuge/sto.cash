namespace StoCash.Api.Endpoints;

/// <summary>
/// One page of an already-ordered list, for clients that scroll it in pages
/// (the phone's lists load the next page as they reach the end). Both values
/// are optional and the defaults return the whole list, so callers that never
/// asked for pages — the web console — see no change.
/// </summary>
internal static class Paging
{
	internal const int MaxLimit = 100;

	internal static IEnumerable<T> Of<T>(IReadOnlyList<T> items, int? offset, int? limit)
	{
		if (offset is null && limit is null)
		{
			return items;
		}

		var skip = Math.Max(0, offset ?? 0);
		var take = Math.Clamp(limit ?? MaxLimit, 1, MaxLimit);
		return items.Skip(skip).Take(take);
	}
}
