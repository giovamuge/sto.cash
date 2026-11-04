using Microsoft.Maui.Graphics.Platform;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Behaviors;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using IImage = Microsoft.Maui.Graphics.IImage;
using ImageFormat = Microsoft.Maui.Graphics.ImageFormat;

namespace StoCash.Mobile.Views;

/// <summary>
/// Photo, name and link at the top of the Profile tab. Tapping the photo
/// offers to choose one from the library or remove it; the chosen photo is
/// scaled to 512 px and sent as JPEG, so a camera original never travels.
/// </summary>
internal sealed partial class PublicProfileScreen
{
	private const int AvatarSide = 512;

	private View Header()
	{
		var name = Typography.Title2(model.Profile?.DisplayName ?? model.DisplayName);
		name.HorizontalTextAlignment = TextAlignment.Center;

		var stack = new VerticalStackLayout { Spacing = 6, Children = { Avatar(), name } };

		// The link once: in the share card while the page is visible, here
		// otherwise — or, before there is a profile, what creating one gives.
		if (model.Profile is null)
		{
			stack.Children.Add(Centered(Typography.Footnote(Strings.Web("profile.createHint"))));
		}
		else if (!model.Profile.IsPublished && model.Link is { } link)
		{
			var line = Centered(
				Typography.Footnote(link[(link.IndexOf("//", StringComparison.Ordinal) + 2)..])
			);
			line.FontFamily = Theme.Type.Mono;
			stack.Children.Add(line);
		}

		return stack;
	}

	private static Label Centered(Label label)
	{
		label.HorizontalTextAlignment = TextAlignment.Center;
		return label;
	}

	private View Avatar()
	{
		View content = model.Avatar is { } bytes
			? new Image
			{
				Source = ImageSource.FromStream(() => new MemoryStream(bytes)),
				Aspect = Aspect.AspectFill,
			}
			: Initial();

		var circle = new Border
		{
			WidthRequest = 96,
			HeightRequest = 96,
			StrokeThickness = 0,
			StrokeShape = new RoundRectangle { CornerRadius = 48 },
			BackgroundColor = Theme.Role.Accent,
			HorizontalOptions = LayoutOptions.Center,
			Margin = new Thickness(0, 0, 0, 8),
			Content = content,
		};
		circle.GestureRecognizers.Add(
			new TapGestureRecognizer { Command = new Command(async () => await PhotoAsync()) }
		);
		SemanticProperties.SetDescription(circle, Strings.Web("link.avatar.title"));
		return NativePress.Highlight(circle);
	}

	private Label Initial()
	{
		var letter = Typography.Title1(
			(model.Profile?.DisplayName ?? model.DisplayName).Trim() is { Length: > 0 } shown
				? shown[..1].ToUpperInvariant()
				: "?"
		);
		letter.TextColor = Colors.White;
		letter.HorizontalOptions = LayoutOptions.Center;
		letter.VerticalOptions = LayoutOptions.Center;
		return letter;
	}

	/// <summary>Choose or remove, as an action sheet; nothing happens before a profile exists.</summary>
	private async Task PhotoAsync()
	{
		if (model.Profile is null)
		{
			return;
		}

		var choose = Strings.Web(model.Avatar is null ? "link.avatar.add" : "link.avatar.change");
		var remove = Strings.Web("link.avatar.remove");
		var choice = model.Avatar is null
			? await DisplayActionSheetAsync(null, Strings.Web("common.cancel"), null, choose)
			: await DisplayActionSheetAsync(null, Strings.Web("common.cancel"), remove, choose);

		if (choice == remove && await model.RemoveAvatarAsync())
		{
			Render();
		}
		else if (choice == choose)
		{
			await ChooseAsync();
		}
	}

	private async Task ChooseAsync()
	{
		var picked = (await MediaPicker.Default.PickPhotosAsync()).FirstOrDefault();
		if (picked is null)
		{
			return;
		}

		await using var stream = await picked.OpenReadAsync();
		var image = PlatformImage.FromStream(stream);
		IImage scaled =
			image.Width > AvatarSide || image.Height > AvatarSide
				? image.Downsize(AvatarSide, AvatarSide, disposeOriginal: true)
				: image;
		var jpeg = await Task.Run(() => scaled.AsBytes(ImageFormat.Jpeg, 0.85f));

		if (await model.SetAvatarAsync(jpeg))
		{
			Render();
		}
		else
		{
			await DisplayAlertAsync(Strings.Web("link.avatar.failed"), null, "OK");
		}
	}
}
