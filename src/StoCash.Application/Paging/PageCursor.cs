using System.Buffers;
using System.Buffers.Binary;
using System.Buffers.Text;

namespace StoCash.Application.Paging;

/// <summary>
/// A position in a list ordered newest first: the sort key and id of the last
/// row a client was given, so the next page can start strictly after it.
///
/// A cursor is plain URL-safe text that a client hands back untouched. Nothing
/// is signed: every list is filtered by its owner before the cursor is looked
/// at, so a forged one can only move within the caller's own rows. What it can
/// never do is fail the request — the accessors clamp what a forgery could
/// make out of range, and <see cref="TryParse"/> refuses text that is not one.
/// </summary>
/// <param name="Key">
/// The instant's UTC ticks, or a day number for lists ordered by a due date;
/// negative for a row with no due date.
/// </param>
public readonly record struct PageCursor(long Key, Guid Id)
{
	private const int ByteLength = sizeof(long) + 16;

	public static PageCursor At(DateTimeOffset instant, Guid id) => new(instant.UtcTicks, id);

	public static PageCursor On(DateOnly day, Guid id) => new(day.DayNumber, id);

	public static PageCursor Undated(Guid id) => new(-1, id);

	public DateTimeOffset Instant =>
		new(Math.Clamp(Key, 0, DateTime.MaxValue.Ticks), TimeSpan.Zero);

	public bool IsUndated => Key < 0;

	public DateOnly Day =>
		DateOnly.FromDayNumber((int)Math.Clamp(Key, 0, DateOnly.MaxValue.DayNumber));

	public string Format()
	{
		Span<byte> bytes = stackalloc byte[ByteLength];
		BinaryPrimitives.WriteInt64BigEndian(bytes, Key);
		Id.TryWriteBytes(bytes[sizeof(long)..]);
		return Base64Url.EncodeToString(bytes);
	}

	public static bool TryParse(string? text, out PageCursor cursor)
	{
		cursor = default;
		if (string.IsNullOrEmpty(text) || text.Length > 2 * ByteLength)
		{
			return false;
		}

		// The status-returning overload: TryDecodeFromChars throws on a
		// character that is not in the alphabet, and a request cannot be
		// allowed to fault on text it was handed.
		Span<byte> bytes = stackalloc byte[ByteLength];
		var status = Base64Url.DecodeFromChars(text, bytes, out var consumed, out var written);
		if (status != OperationStatus.Done || consumed != text.Length || written != ByteLength)
		{
			return false;
		}

		cursor = new PageCursor(
			BinaryPrimitives.ReadInt64BigEndian(bytes),
			new Guid(bytes[sizeof(long)..])
		);
		return true;
	}
}
