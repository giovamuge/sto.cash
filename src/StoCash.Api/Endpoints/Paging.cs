using StoCash.Application.Paging;

namespace StoCash.Api.Endpoints;

/// <summary>
/// The paging of a list route, the same on all of them: <c>?limit=</c> (at
/// most <see cref="PageRequest.MaxLimit"/>) and <c>?cursor=</c>, an opaque
/// value the previous page handed back in <c>X-Next-Cursor</c>. The body stays
/// a plain JSON array. Neither parameter returns the whole list, as the lists
/// did before they could be paged. <c>?offset=</c> still works where it did,
/// for the phone, and gives way to a cursor.
/// </summary>
internal static class Paging
{
	internal const string NextCursorHeader = "X-Next-Cursor";

	/// <summary>False when the cursor is not one this API ever handed out.</summary>
	internal static bool TryRead(int? limit, int? offset, string? cursor, out PageRequest request)
	{
		request = default;
		PageCursor? after = null;
		if (cursor is not null)
		{
			if (!PageCursor.TryParse(cursor, out var parsed))
			{
				return false;
			}

			after = parsed;
		}

		request = new PageRequest(limit, offset, after);
		return true;
	}

	internal static IResult InvalidCursor() =>
		ApiProblem.BadRequest("invalid_cursor", "The cursor is not valid.");

	/// <summary>The page's rows as the body, and where the next one starts as a header.</summary>
	internal static IResult Respond<T, TResponse>(
		Page<T> page,
		HttpResponse response,
		Func<T, TResponse> map
	)
	{
		if (page.Next is { } next)
		{
			response.Headers[NextCursorHeader] = next.Format();
		}

		return TypedResults.Ok(page.Items.Select(map).ToArray());
	}
}
