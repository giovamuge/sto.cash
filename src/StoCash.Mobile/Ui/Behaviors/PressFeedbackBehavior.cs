namespace StoCash.Mobile.Ui.Behaviors;

/// <summary>
/// The haptic tick a control gives when it is pressed, and nothing else.
///
/// No motion: no scale, no sink, no transition. Movement was tried and removed
/// — the feedback that stays is the one the finger notices without the eye
/// having to.
///
/// Attached to a real Button because it is the only cross-platform control
/// that reports touch-down separately from touch-up, and the tick has to land
/// on the way down rather than on release.
/// </summary>
internal sealed class PressFeedbackBehavior : Behavior<Button>
{
	/// <summary>
	/// Off for surfaces that move under the finger — a row inside a scroll,
	/// where a tick on every touch reads as noise rather than as an answer.
	/// </summary>
	public bool Haptic { get; set; } = true;

	protected override void OnAttachedTo(Button button)
	{
		base.OnAttachedTo(button);
		button.Pressed += OnPressed;
	}

	protected override void OnDetachingFrom(Button button)
	{
		button.Pressed -= OnPressed;
		base.OnDetachingFrom(button);
	}

	private void OnPressed(object? sender, EventArgs e)
	{
		if (!Haptic)
		{
			return;
		}

		try
		{
			HapticFeedback.Default.Perform(HapticFeedbackType.Click);
		}
		catch (FeatureNotSupportedException)
		{
			// No haptic engine, or the setting is off. Not a reason to fail a touch.
		}
	}

	internal static Shadow Relief(Point offset) =>
		new()
		{
			Brush = new SolidColorBrush(Theme.Ember),
			Offset = offset,
			Radius = 0,
			Opacity = 1f,
		};
}
