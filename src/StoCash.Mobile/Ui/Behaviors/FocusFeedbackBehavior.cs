namespace StoCash.Mobile.Ui.Behaviors;

/// <summary>
/// The field answers being focused: its frame thickens to the ink rule and
/// takes the accent, and lets go when focus leaves.
///
/// The frame changes, the layout does not. Nothing moves and nothing scales:
/// the point is to say where the caret is, and a field that grows when touched
/// nudges everything under it for no information gained.
/// </summary>
internal sealed class FocusFeedbackBehavior(Border frame) : Behavior<Entry>
{
	protected override void OnAttachedTo(Entry entry)
	{
		base.OnAttachedTo(entry);
		entry.Focused += OnFocused;
		entry.Unfocused += OnUnfocused;
	}

	protected override void OnDetachingFrom(Entry entry)
	{
		entry.Focused -= OnFocused;
		entry.Unfocused -= OnUnfocused;
		base.OnDetachingFrom(entry);
	}

	// Shared brushes: focusing a field allocates nothing.
	private static readonly SolidColorBrush Focused = new(Theme.Role.Accent);
	private static readonly SolidColorBrush Resting = new(Theme.Role.Separator);

	private void OnFocused(object? sender, FocusEventArgs e)
	{
		frame.Stroke = Focused;
		frame.StrokeThickness = 2;
	}

	private void OnUnfocused(object? sender, FocusEventArgs e)
	{
		frame.Stroke = Resting;
		frame.StrokeThickness = 1;
	}
}
