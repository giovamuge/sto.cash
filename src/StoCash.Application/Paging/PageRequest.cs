namespace StoCash.Application.Paging;

/// <summary>
/// Which part of a list a caller asked for. Asking for nothing is asking for
/// all of it, as every list did before it could be paged — the console still
/// counts from full lists — so paging is something a client opts into.
///
/// <see cref="After"/> is the way through a long list. <see cref="Offset"/> is
/// kept for the clients that page by position (the phone) and is ignored once
/// a cursor is given.
/// </summary>
public readonly record struct PageRequest(int? Limit, int? Offset, PageCursor? After)
{
	public const int DefaultLimit = 100;
	public const int MaxLimit = 200;

	public static PageRequest Everything => default;

	public bool IsPaged => Limit is not null || Offset is not null || After is not null;

	public int Take => Math.Clamp(Limit ?? DefaultLimit, 1, MaxLimit);

	public int Skip => After is null ? Math.Max(0, Offset ?? 0) : 0;
}
