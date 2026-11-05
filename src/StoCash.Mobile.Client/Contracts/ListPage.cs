namespace StoCash.Mobile.Client.Contracts;

/// <summary>
/// Which slice of a list to read: the page after <paramref name="Cursor"/>
/// (null for the first), at most <paramref name="Limit"/> rows. The cursor is
/// the API's own, handed back untouched.
/// </summary>
public readonly record struct ListPage(string? Cursor, int Limit);

/// <summary>One page of a list, and where the next starts (null on the last).</summary>
public sealed record Page<T>(IReadOnlyList<T> Items, string? Next);
