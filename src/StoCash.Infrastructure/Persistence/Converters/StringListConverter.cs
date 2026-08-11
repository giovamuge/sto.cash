using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace StoCash.Infrastructure.Persistence.Converters;

/// <summary>
/// Stores a small ordered string list in a single newline-delimited column.
/// A dedicated table for a handful of keywords per source would cost a join
/// on every read for no benefit at this scale.
///
/// The paired <see cref="ValueComparer{T}"/> is required: without it EF Core
/// compares the converted strings by reference and silently misses edits to
/// the list contents.
/// </summary>
public static class StringListConverter
{
	private const char Separator = '\n';

	public static ValueConverter<IReadOnlyList<string>, string> Converter { get; } =
		new(list => string.Join(Separator, list), raw => Split(raw));

	public static ValueComparer<IReadOnlyList<string>> Comparer { get; } =
		new(
			(left, right) => left!.SequenceEqual(right!),
			list => list.Aggregate(0, (hash, item) => HashCode.Combine(hash, item.GetHashCode())),
			list => list.ToArray()
		);

	private static IReadOnlyList<string> Split(string raw) =>
		raw.Length == 0 ? [] : raw.Split(Separator, StringSplitOptions.RemoveEmptyEntries);
}
