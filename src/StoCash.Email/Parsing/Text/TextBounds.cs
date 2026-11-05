namespace StoCash.Email.Parsing.Text;

/// <summary>
/// How much of any one text — subject, body, a PDF's text layer — the parser
/// reads. A bank writes a few kilobytes; a message can be made of megabytes,
/// and every pass after this one costs in proportion. What lies past the cap
/// is not read at all, which can cost a notification nothing a bank sends.
/// </summary>
public static class TextBounds
{
	public const int MaxChars = 256 * 1024;

	public static string Clip(string text) => text.Length <= MaxChars ? text : text[..MaxChars];
}
