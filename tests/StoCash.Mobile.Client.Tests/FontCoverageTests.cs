using System.Buffers.Binary;
using System.Runtime.CompilerServices;

namespace StoCash.Mobile.Client.Tests;

/// <summary>
/// The app's own typefaces hold the characters it writes. A font without them
/// loads and raises nothing: the phone draws the text in another face.
/// </summary>
public class FontCoverageTests
{
	private const string Accents = "àèéìòùÀÈÉÌÒÙ€·•…“”’–—";

	[Theory]
	[InlineData("SpaceGrotesk.ttf")]
	[InlineData("SpaceGroteskBold.ttf")]
	[InlineData("JetBrainsMono.ttf")]
	[InlineData("JetBrainsMonoBold.ttf")]
	public void Every_everyday_character_is_in_the_font(string file)
	{
		var characters = Enumerable.Range('!', '~' - '!' + 1).Select(code => (char)code);
		var ranges = CharacterRanges(File.ReadAllBytes(Path.Combine(FontFolder(), file)));

		Assert.Empty(
			characters
				.Concat(Accents)
				.Where(character =>
					!ranges.Exists(range => character >= range.First && character <= range.Last)
				)
		);
	}

	/// <summary>The segments of the font's format 4 character map.</summary>
	private static List<(int First, int Last)> CharacterRanges(byte[] font)
	{
		var map = Enumerable
			.Range(0, Word(font, 4))
			.Select(index => 12 + (16 * index))
			.Where(entry => font.AsSpan(entry, 4).SequenceEqual("cmap"u8))
			.Select(entry => Long(font, entry + 8))
			.Single();
		var table = Enumerable
			.Range(0, Word(font, map + 2))
			.Select(index => map + Long(font, map + 8 + (8 * index)))
			.First(offset => Word(font, offset) == 4);

		var segments = Word(font, table + 6) / 2;
		return Enumerable
			.Range(0, segments)
			.Select(index =>
				(
					First: Word(font, table + 16 + (2 * (segments + index))),
					Last: Word(font, table + 14 + (2 * index))
				)
			)
			.ToList();
	}

	private static int Word(byte[] font, int offset) =>
		BinaryPrimitives.ReadUInt16BigEndian(font.AsSpan(offset));

	private static int Long(byte[] font, int offset) =>
		(int)BinaryPrimitives.ReadUInt32BigEndian(font.AsSpan(offset));

	private static string FontFolder([CallerFilePath] string source = "") =>
		Path.Combine(Path.GetDirectoryName(source)!, "../../src/StoCash.Mobile/Resources/Fonts");
}
