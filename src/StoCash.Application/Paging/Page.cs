namespace StoCash.Application.Paging;

/// <param name="Next">Where the following page starts; null on the last one.</param>
public sealed record Page<T>(IReadOnlyList<T> Items, PageCursor? Next)
{
	public static Page<T> Empty { get; } = new([], null);
}
