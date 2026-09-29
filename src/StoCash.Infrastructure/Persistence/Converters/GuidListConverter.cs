using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace StoCash.Infrastructure.Persistence.Converters;

/// <summary>
/// A short ordered list of ids in one comma-separated column — the accounts a
/// public profile shows, in display order. Order is the point, so a join table
/// would need a position column to say what this column says by itself.
/// </summary>
public static class GuidListConverter
{
	private const char Separator = ',';

	public static ValueConverter<IReadOnlyList<Guid>, string> Converter { get; } =
		new(list => string.Join(Separator, list), raw => Split(raw));

	public static ValueComparer<IReadOnlyList<Guid>> Comparer { get; } =
		new(
			(left, right) => left!.SequenceEqual(right!),
			list => list.Aggregate(0, (hash, item) => HashCode.Combine(hash, item)),
			list => list.ToArray()
		);

	private static IReadOnlyList<Guid> Split(string raw) =>
		raw.Length == 0
			? []
			: [.. raw.Split(Separator, StringSplitOptions.RemoveEmptyEntries).Select(Guid.Parse)];
}
