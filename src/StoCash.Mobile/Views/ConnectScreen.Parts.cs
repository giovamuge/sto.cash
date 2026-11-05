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
