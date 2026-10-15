#if IOS
using CoreAnimation;
using Foundation;
using UIKit;

namespace StoCash.Mobile.Ui.Behaviors;

/// <summary>The animations and haptic a press uses, built once per view.</summary>
internal static partial class NativePress
{
	private sealed partial class Press
	{
		/// <summary>
		/// From iOS 17.5 a generator belongs to the view it plays for, so the
		/// system can place the feedback; before that, the plain constructor.
		/// </summary>
		private static UIImpactFeedbackGenerator Haptic(UIView view) =>
			OperatingSystem.IsIOSVersionAtLeast(17, 5)
				? UIImpactFeedbackGenerator.GetFeedbackGenerator(UIImpactFeedbackStyle.Light, view)
				: new UIImpactFeedbackGenerator(UIImpactFeedbackStyle.Light);

		private static (CAPropertyAnimation Down, CAPropertyAnimation Up) Spring()
		{
			var down = CABasicAnimation.FromKeyPath("transform.scale");
			down.To = NSNumber.FromDouble(0.96);
			down.Duration = 0.1;
			down.FillMode = CAFillMode.Forwards;
			down.RemovedOnCompletion = false;
			down.TimingFunction = CAMediaTimingFunction.FromName(CAMediaTimingFunction.EaseOut);

			var up = new CASpringAnimation
			{
				KeyPath = "transform.scale",
				From = NSNumber.FromDouble(0.96),
				To = NSNumber.FromDouble(1),
				Damping = 14,
				Stiffness = 320,
			};
			up.Duration = up.SettlingDuration;
			return (down, up);
		}

		private static (CAPropertyAnimation Down, CAPropertyAnimation Up) Dim()
		{
			var down = CABasicAnimation.FromKeyPath("opacity");
			down.To = NSNumber.FromDouble(0.55);
			down.Duration = 0.08;
			down.FillMode = CAFillMode.Forwards;
			down.RemovedOnCompletion = false;

			var up = CABasicAnimation.FromKeyPath("opacity");
			up.From = NSNumber.FromDouble(0.55);
			up.To = NSNumber.FromDouble(1);
			up.Duration = 0.2;
			return (down, up);
		}
	}
}
#endif
