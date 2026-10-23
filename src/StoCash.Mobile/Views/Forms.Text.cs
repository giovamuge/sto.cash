using StoCash.Mobile.Ui;

namespace StoCash.Mobile.Views;

/// <summary>The text lines a form is made of besides its fields.</summary>
internal static partial class Forms
{
	internal static Label Error() =>
		new()
		{
			TextColor = Theme.Role.Danger,
			FontFamily = Theme.Type.Sans,
			FontSize = Theme.TextSize.Footnote,
			Margin = new Thickness(0, 0, 0, 12),
		};

	internal static Label Heading(string text) =>
		new()
		{
			Text = text,
			TextColor = Theme.Role.Label,
			FontFamily = Theme.Type.SansBold,
			FontSize = Theme.TextSize.Title1,
			Margin = new Thickness(0, 0, 0, 24),
		};

	/// <summary>An explanation under a heading, or an empty-state line.</summary>
	internal static Label Note(string text) =>
		new()
		{
			Text = text,
			TextColor = Theme.Role.Secondary,
			FontFamily = Theme.Type.Sans,
			FontSize = Theme.TextSize.Subhead,
		};
}
