#if IOS
using Microsoft.Maui.Handlers;
using UIKit;
#endif

namespace StoCash.Mobile.Ui.Behaviors;

/// <summary>
/// Press feedback done the way the platform does it, at the platform layer.
///
/// On iOS every button springs down while touched and back on release, with
/// a light system haptic on activation; tappable surfaces (rows, tiles) dim
/// while pressed, like a table cell. The animations are Core Animation
/// objects built once per view and re-added on each touch — Core Animation
/// copies them — so a press allocates nothing on the managed heap and never
/// touches the .NET layout pass. Reduce Motion turns the movement off; the
/// haptic and the dim remain. Android keeps the platform's own ripple.
/// </summary>
internal static partial class NativePress
{
	/// <summary>Once, at startup: every Button in the app gets the spring.</summary>
	internal static void Register()
	{
#if IOS
		ButtonHandler.Mapper.AppendToMapping(
			"StoCashPress",
			static (handler, _) => Press.Attach(handler.PlatformView, Press.Kind.Spring)
		);
#endif
	}

	/// <summary>A tappable surface that is not a Button: dims while pressed.</summary>
	internal static T Highlight<T>(T view)
		where T : View
	{
#if IOS
		view.HandlerChanged += AttachHighlight;
#endif
		return view;
	}

#if IOS
	private static void AttachHighlight(object? sender, EventArgs args)
	{
		if (sender is View { Handler.PlatformView: UIView platform })
		{
			Press.Attach(platform, Press.Kind.Dim);
		}
	}
#endif
}
