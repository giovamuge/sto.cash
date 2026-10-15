#if IOS
using CoreAnimation;
using UIKit;
#endif

namespace StoCash.Mobile.Ui.Behaviors;

/// <summary>
/// Moving between the steps of a flow: the next step slides in from the
/// trailing edge, going back slides the previous one in from the leading edge
/// — the direction says which way through the flow you went.
///
/// It is Core Animation's own push transition, attached to the host's layer
/// just before its content is swapped: the render server animates the
/// snapshot of the old content against the new one, so no managed code runs
/// per frame and layout happens once. The three transitions are built once
/// for the life of the app (Core Animation copies what it is given). Reduce
/// Motion gets a cross-fade instead of movement.
/// </summary>
internal static class StepTransition
{
	/// <summary>Call immediately before replacing the host's content.</summary>
	internal static void Play(View host, bool forward)
	{
#if IOS
		if (host.Handler?.PlatformView is not UIView view)
		{
			return;
		}

		view.ClipsToBounds = true;
		view.Layer.AddAnimation(
			UIAccessibility.IsReduceMotionEnabled ? Fade
				: forward ? Forward
				: Back,
			"stocash.step"
		);
#endif
	}

#if IOS
	private static readonly CATransition Forward = Push(CATransition.TransitionFromRight);
	private static readonly CATransition Back = Push(CATransition.TransitionFromLeft);
	private static readonly CATransition Fade = new()
	{
		Type = CATransition.TransitionFade,
		Duration = 0.2,
	};

	private static CATransition Push(string from) =>
		new()
		{
			Type = CATransition.TransitionPush,
			Subtype = from,
			Duration = 0.32,
			TimingFunction = CAMediaTimingFunction.FromName(CAMediaTimingFunction.EaseInEaseOut),
		};
#endif
}
