using StoCash.Mobile.Client.Rules;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.Views;

/// <summary>
/// The pieces every step is made of: numbered instructions as rows — a row
/// that can be done from the phone is tappable — values that copy on a tap,
/// and a block of code with Copy under it.
/// </summary>
internal sealed partial class ConnectScreen
{
	private static View Instruction(int number, string text, Action? tapped = null) =>
		Rows.Row(text, leading: Rows.Icon($"{number}", Theme.Role.Accent), tapped: tapped);

	/// <summary>A value to paste somewhere else: tapping the row copies it.</summary>
	private static View Copyable(string label, string value) =>
		Rows.Value(
			label,
			value,
			() =>
			{
				_ = Clipboard.Default.SetTextAsync(value);
				_ = Feedback.CopiedAsync();
			},
			mono: true
		);

	private static View Code(string text)
	{
		var body = Typography.Footnote(text, Theme.Role.Secondary);
		body.FontFamily = Theme.Type.Mono;
		body.LineBreakMode = LineBreakMode.CharacterWrap;
		var copy = Buttons.Plain(
			Strings.Web("common.copy"),
			new Command(async () =>
			{
				await Clipboard.Default.SetTextAsync(text);
				await Feedback.CopiedAsync();
			})
		);
		return Surfaces.Card(new VerticalStackLayout { Spacing = 8, Children = { body, copy } });
	}

	/// <summary>A one-of-several choice as a radio row.</summary>
	private static View Choice(string title, string? subtitle, bool selected, Action chosen) =>
		Rows.Radio(title, subtitle, selected, chosen);

	private static int IndexOf(IReadOnlyList<ConnectStep> steps, ConnectStep step)
	{
		for (var index = 0; index < steps.Count; index++)
		{
			if (steps[index] == step)
			{
				return index;
			}
		}
		return 0;
	}
}
