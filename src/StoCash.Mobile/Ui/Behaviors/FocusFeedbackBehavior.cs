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

	private void OnFocused(object? sender, FocusEventArgs e)
	{
		frame.Stroke = new SolidColorBrush(Theme.Ember);
		frame.StrokeThickness = Theme.Metric.Border;
	}

	private void OnUnfocused(object? sender, FocusEventArgs e)
	{
		frame.Stroke = new SolidColorBrush(Theme.Ink.Default);
		frame.StrokeThickness = Theme.Metric.BorderThin;
	}
}
