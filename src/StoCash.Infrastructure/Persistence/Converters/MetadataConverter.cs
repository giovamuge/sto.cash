using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace StoCash.Infrastructure.Persistence.Converters;

/// <summary>
/// A payment's metadata as one JSON object in a text column. Read and written
/// whole, never queried by key, so a table of its own would buy nothing. The
/// serializer is source-generated: no reflection on the way in or out.
/// </summary>
public static class MetadataConverter
{
	public static ValueConverter<IReadOnlyDictionary<string, string>?, string?> Converter { get; } =
		new(
			metadata =>
				metadata == null
					? null
					: JsonSerializer.Serialize(
						new Dictionary<string, string>(metadata),
						MetadataJsonContext.Default.DictionaryStringString
					),
			raw =>
				raw == null
					? null
					: JsonSerializer.Deserialize(
						raw,
						MetadataJsonContext.Default.DictionaryStringString
					)
		);

	public static ValueComparer<IReadOnlyDictionary<string, string>?> Comparer { get; } =
		new(
			(left, right) =>
				left == null
					? right == null
					: right != null
						&& left.Count == right.Count
						&& left.All(pair =>
							right.ContainsKey(pair.Key) && right[pair.Key] == pair.Value
						),
			metadata =>
				metadata == null
					? 0
					: metadata.Aggregate(
						0,
						(hash, pair) => hash ^ HashCode.Combine(pair.Key, pair.Value)
					),
			metadata => metadata == null ? null : new Dictionary<string, string>(metadata)
		);
}

[JsonSerializable(typeof(Dictionary<string, string>))]
internal sealed partial class MetadataJsonContext : JsonSerializerContext;
