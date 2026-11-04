namespace StoCash.Application.Tests;

/// <summary>
/// The cursor is a position in a list, handed to a client as text it only
/// ever gives back. Anything else it sends is refused, never half-read.
/// </summary>
public sealed class PageCursorTests
{
	[Fact]
	public void A_formatted_cursor_parses_back_to_the_same_position()
	{
		var at = new DateTimeOffset(2026, 11, 2, 12, 15, 47, TimeSpan.FromHours(2));
		var cursor = PageCursor.At(at, Guid.NewGuid());

		var parsed = PageCursor.TryParse(cursor.Format(), out var read);

		Assert.True(parsed);
		Assert.Equal(cursor, read);
		Assert.Equal(at, read.Instant);
	}

	[Fact]
	public void A_day_position_survives_the_round_trip()
	{
		var cursor = PageCursor.On(new DateOnly(2026, 3, 1), Guid.NewGuid());

		Assert.True(PageCursor.TryParse(cursor.Format(), out var read));
		Assert.Equal(new DateOnly(2026, 3, 1), read.Day);
	}

	[Fact]
	public void The_text_is_safe_in_a_query_string()
	{
		var text = PageCursor.At(DateTimeOffset.UtcNow, Guid.NewGuid()).Format();

		Assert.Equal(Uri.EscapeDataString(text), text);
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("not a cursor")]
	[InlineData("AAAA")]
	[InlineData("!!!!")]
	public void Text_that_is_not_a_cursor_is_refused(string? text)
	{
		Assert.False(PageCursor.TryParse(text, out _));
	}
}
