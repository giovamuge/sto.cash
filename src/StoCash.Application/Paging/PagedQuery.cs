using Microsoft.EntityFrameworkCore;

namespace StoCash.Application.Paging;

public static class PagedQuery
{
	/// <summary>
	/// Reads the requested part of a query that is already ordered, newest
	/// first, and already starts after the cursor. One row more than the page
	/// is asked for: its presence is the only way to know a next page exists
	/// without counting the table, and it is dropped before returning.
	/// </summary>
	public static async Task<Page<T>> ToPageAsync<T>(
		this IQueryable<T> ordered,
		PageRequest request,
		Func<T, PageCursor> cursorOf,
		CancellationToken cancellationToken
	)
	{
		if (!request.IsPaged)
		{
			return new Page<T>(await ordered.ToListAsync(cancellationToken), null);
		}

		var rows = await ordered
			.Skip(request.Skip)
			.Take(request.Take + 1)
			.ToListAsync(cancellationToken);

		if (rows.Count <= request.Take)
		{
			return new Page<T>(rows, null);
		}

		rows.RemoveAt(request.Take);
		return new Page<T>(rows, cursorOf(rows[^1]));
	}
}
