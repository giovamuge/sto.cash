namespace StoCash.Application.Tests;

/// <summary>Reads a whole list a page at a time, the way a client follows the cursor.</summary>
internal static class PagingWalk
{
	public static async Task<List<T>> AllAsync<T>(int limit, Func<PageCursor?, Task<Page<T>>> fetch)
	{
		var all = new List<T>();
		PageCursor? after = null;
		var pages = 0;
		do
		{
			var page = await fetch(after);
			Assert.True(page.Items.Count <= limit);
			all.AddRange(page.Items);
			after = page.Next;
		} while (after is not null && ++pages < 50);

		return all;
	}
}
