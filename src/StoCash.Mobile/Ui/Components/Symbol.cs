#if IOS
using Microsoft.Maui.Platform;
using UIKit;
#endif

namespace StoCash.Mobile.Ui.Components;

/// <summary>
/// An SF Symbol, drawn by the system: it matches the weight of the text next
/// to it and scales with Dynamic Type (HIG, Icons). .NET MAUI cannot load a
/// symbol by name, so the native image view gets it once its handler exists.
/// Other platforms show a text glyph standing for it.
/// </summary>
internal static class Symbol
{
	public static View Create(string name, Color tint, double size, string fallback)
	{
#if IOS
		var image = new Image
		{
			WidthRequest = size,
			HeightRequest = size,
			HorizontalOptions = LayoutOptions.Center,
			VerticalOptions = LayoutOptions.Center,
		};
		image.HandlerChanged += (_, _) =>
		{
			if (image.Handler?.PlatformView is UIImageView view)
			{
				view.Image = UIImage.GetSystemImage(
					name,
					UIImageSymbolConfiguration.Create(
						(nfloat)(size * 0.8),
						UIImageSymbolWeight.Semibold
					)
				);
				view.TintColor = tint.ToPlatform();
				view.ContentMode = UIViewContentMode.ScaleAspectFit;
			}
		};
		AutomationProperties.SetIsInAccessibleTree(image, false);
		return image;
#else
		var label = Typography.Headline(fallback, tint);
		label.HorizontalOptions = LayoutOptions.Center;
		label.VerticalOptions = LayoutOptions.Center;
		AutomationProperties.SetIsInAccessibleTree(label, false);
		return label;
#endif
	}
}
