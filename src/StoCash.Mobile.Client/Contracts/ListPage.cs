namespace StoCash.Mobile.Client.Contracts;

/// <summary>Which slice of a list to read: skip <paramref name="Offset"/>, take <paramref name="Limit"/>.</summary>
public readonly record struct ListPage(int Offset, int Limit);
