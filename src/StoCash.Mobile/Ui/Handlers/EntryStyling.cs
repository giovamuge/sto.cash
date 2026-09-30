namespace StoCash.Mobile.Ui.Handlers;

/// <summary>
/// Strips the native chrome off every Entry, once, for all of them.
///
/// MAUI has no cross-platform way to turn a text field's own border off, so an
/// Entry inside a styled Border draws two: ours, and UIKit's rounded rect
/// inside it. A handler mapper is the platform seam MAUI provides for exactly
/// this — appended rather than replaced, so everything MAUI already does to an
/// Entry still happens first.
/// </summary>
internal static class EntryStyling
{
	internal static void Apply()
	{
		Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping(
			nameof(EntryStyling),
			static (handler, _) =>
			{
#if IOS
				handler.PlatformView.BorderStyle = UIKit.UITextBorderStyle.None;
				handler.PlatformView.BackgroundColor = UIKit.UIColor.Clear;
#elif ANDROID
				// The underline is a background drawable, not a border.
				handler.PlatformView.Background = null;
				handler.PlatformView.SetPadding(0, 0, 0, 0);
#endif
			}
		);
	}
}
