namespace StoCash.Mobile.Ui.Components;

/// <summary>
/// Labels in Apple's text styles (<see cref="Theme.TextSize"/>): one call per
/// level of the hierarchy, so a screen picks "headline" or "footnote" rather
/// than a point size, and every screen agrees on what each level looks like.
/// </summary>
internal static class Typography
{
	/// <summary>
	/// The console's labels are often lower case ("account holder") or shouted
	/// ("REVOKE"); a phone row or button reads them in sentence case.
	/// </summary>
	public static string Sentence(string text)
	{
		if (text.Length == 0)
		{
			return text;
		}

		// Short capitals are an acronym (IBAN, BIC), not shouting.
		var shouted = text.Length > 5 && text == text.ToUpperInvariant();
		return char.ToUpperInvariant(text[0])
			+ (shouted ? text[1..].ToLowerInvariant() : text[1..]);
	}

	public static Label LargeTitle(string text) =>
		Build(text, Theme.TextSize.LargeTitle, true, null);

	public static Label Title1(string text) => Build(text, Theme.TextSize.Title1, true, null);

	public static Label Title2(string text) => Build(text, Theme.TextSize.Title2, true, null);

	public static Label Title3(string text) => Build(text, Theme.TextSize.Title3, true, null);

	public static Label Headline(string text, Color? color = null) =>
		Build(text, Theme.TextSize.Headline, true, color);

	public static Label Body(string text, Color? color = null) =>
		Build(text, Theme.TextSize.Body, false, color);

	public static Label Callout(string text, Color? color = null) =>
		Build(text, Theme.TextSize.Callout, false, color);

	/// <summary>Secondary text under a title or a row.</summary>
	public static Label Subhead(string text, Color? color = null) =>
		Build(text, Theme.TextSize.Subhead, false, color ?? Theme.Role.Secondary);

	/// <summary>Group headers, hints under fields, fine print.</summary>
	public static Label Footnote(string text, Color? color = null) =>
		Build(text, Theme.TextSize.Footnote, false, color ?? Theme.Role.Secondary);

	public static Label Caption(string text, Color? color = null, bool bold = false) =>
		Build(text, Theme.TextSize.Caption, bold, color ?? Theme.Role.Tertiary);

	private static Label Build(string text, double size, bool bold, Color? color) =>
		new()
		{
			Text = text,
			FontSize = size,
			FontFamily = bold ? Theme.Type.SansBold : Theme.Type.Sans,
			TextColor = color ?? Theme.Role.Label,
			LineBreakMode = LineBreakMode.WordWrap,
		};
}
