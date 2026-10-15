namespace StoCash.Mobile.Ui.Components;

/// <summary>
/// The panels everything sits on, and the small type that labels them.
///
/// `Section` names the endpoint it drives and `Card` does not — the same split
/// the web console makes, where a card is a surface outside the console and a
/// section is an operation inside it.
/// </summary>
internal static class Surfaces
{
	/// <summary>
	/// A quiet card: the surface color on the page, rounded, no border. Used
	/// for the one thing a screen is about, not to box every group.
	/// </summary>
	public static Border Card(View content, Color? background = null) =>
		new()
		{
			BackgroundColor = background ?? Theme.Role.Surface,
			StrokeThickness = 0,
			StrokeShape = new RoundRectangle { CornerRadius = 16 },
			Padding = 16,
			Content = content,
		};

	/// <summary>
	/// A titled group, the iOS inset-grouped way: a small header above, the
	/// content on a rounded surface. The header sits outside the container,
	/// so a group costs a line of text rather than a colored bar and a frame.
	/// </summary>
	public static View Section(string title, View content)
	{
		var header = Typography.Footnote(title.ToUpperInvariant(), Theme.Role.Tertiary);
		header.Margin = new Thickness(4, 0, 4, 6);
		SemanticProperties.SetHeadingLevel(header, SemanticHeadingLevel.Level2);
		SemanticProperties.SetDescription(header, title);

		return new VerticalStackLayout
		{
			Children =
			{
				header,
				new Border
				{
					BackgroundColor = Theme.Role.Surface,
					StrokeThickness = 0,
					StrokeShape = new RoundRectangle { CornerRadius = 14 },
					Padding = 16,
					Content = content,
				},
			},
		};
	}

	/// <summary>The label above a field or a value.</summary>
	public static Label MicroLabel(string text) => Typography.Footnote(Typography.Sentence(text));

	public static Label Title(string text)
	{
		var title = Typography.Title2(text);
		SemanticProperties.SetHeadingLevel(title, SemanticHeadingLevel.Level1);
		return title;
	}

	public static Label Body(string text) => Typography.Body(text);
}
