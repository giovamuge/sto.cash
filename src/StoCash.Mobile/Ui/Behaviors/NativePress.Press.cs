#if IOS
using CoreAnimation;
using Foundation;
using UIKit;

namespace StoCash.Mobile.Ui.Behaviors;

/// <summary>The iOS half: the per-view touch handler and its cached animations.</summary>
internal static partial class NativePress
{
	/// <summary>One per view, holding that view's two animations for its lifetime.</summary>
	private sealed partial class Press : UIGestureRecognizerDelegate
	{
		internal enum Kind
		{
			Spring,
			Dim,
		}

		private static readonly NSString _key = new("stocash.press");
		private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<
			UIView,
			Press
		> _attached = new();

		private readonly UIView _view;
		private readonly UIImpactFeedbackGenerator _haptic;
		private readonly CAPropertyAnimation _down;
		private readonly CAPropertyAnimation _up;

		private Press(UIView view, Kind kind)
		{
			_view = view;
			_haptic = Haptic(view);
			(_down, _up) = kind == Kind.Spring ? Spring() : Dim();
		}

		internal static void Attach(UIView view, Kind kind)
		{
			if (_attached.TryGetValue(view, out _))
			{
				return;
			}

			var press = new Press(view, kind);
			_attached.Add(view, press);

			if (view is UIControl control)
			{
				control.TouchDown += press.OnDown;
				control.TouchUpInside += press.OnActivated;
				control.TouchUpOutside += press.OnUp;
				control.TouchCancel += press.OnUp;
				return;
			}

			// A surface with MAUI's own tap recogniser on it: watch the touch
			// alongside it, never instead of it.
			view.AddGestureRecognizer(
				new UILongPressGestureRecognizer(press.OnTouch)
				{
					MinimumPressDuration = 0.05,
					AllowableMovement = 8,
					CancelsTouchesInView = false,
					Delegate = press,
				}
			);
		}

		public override bool ShouldRecognizeSimultaneously(
			UIGestureRecognizer gestureRecognizer,
			UIGestureRecognizer otherGestureRecognizer
		) => true;

		private void OnTouch(UILongPressGestureRecognizer recogniser)
		{
			switch (recogniser.State)
			{
				case UIGestureRecognizerState.Began:
					Down();
					break;
				case UIGestureRecognizerState.Ended:
					_haptic.ImpactOccurred();
					Up();
					break;
				case UIGestureRecognizerState.Cancelled or UIGestureRecognizerState.Failed:
					Up();
					break;
			}
		}

		private void OnDown(object? sender, EventArgs args)
		{
			_haptic.Prepare();
			Down();
		}

		private void OnActivated(object? sender, EventArgs args)
		{
			_haptic.ImpactOccurred();
			Up();
		}

		private void OnUp(object? sender, EventArgs args) => Up();

		private void Down()
		{
			if (!UIAccessibility.IsReduceMotionEnabled || _down.KeyPath == "opacity")
			{
				_view.Layer.AddAnimation(_down, _key);
			}
		}

		private void Up() => _view.Layer.AddAnimation(_up, _key);
	}
}
#endif
