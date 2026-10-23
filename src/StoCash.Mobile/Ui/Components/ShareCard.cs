using StoCash.Mobile.Client.Rules;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.Ui.Components;

/// <summary>
/// A link ready to send — the console's SharePanel on a phone: a QR for the
/// payer standing in front of you, the link itself, then one prominent Share
/// (WhatsApp, Messages, Mail and every other app, through the system sheet)
/// and a quiet Copy under it. A light card on the page, so the filled Share
/// button is the one thing on it that reads as an action.
/// </summary>
internal static class ShareCard
{
	public static View Build(
		string? title,
		string url,
		string subject,
		string message,
		string? hint
	)
	{
		var qr = new Image
		{
			Source = ImageSource.FromStream(() => new MemoryStream(LinkQr.Png(url))),
			WidthRequest = 180,
			HeightRequest = 180,
			HorizontalOptions = LayoutOptions.Center,
		};
		SemanticProperties.SetDescription(qr, Strings.Web("share.qr"));

		var link = Typography.Callout(url, Theme.Role.Accent);
		link.FontFamily = Theme.Type.Mono;
		link.HorizontalTextAlignment = TextAlignment.Center;
		link.LineBreakMode = LineBreakMode.CharacterWrap;
		link.GestureRecognizers.Add(
			new TapGestureRecognizer
			{
				Command = new Command(async () => await Launcher.Default.OpenAsync(url)),
			}
		);

		var share = Buttons.Cta(
			Strings.Web("share.share"),
			new Command(async () =>
				await Share.Default.RequestAsync(
					new ShareTextRequest
					{
						Title = subject,
						Subject = subject,
						Text = message,
						Uri = url,
					}
				)
			)
		);

		var copy = Buttons.Plain(
			Strings.Web("share.copyLink"),
			new Command(async () =>
			{
				await Clipboard.Default.SetTextAsync(url);
				await Feedback.CopiedAsync();
			})
		);
		copy.HorizontalOptions = LayoutOptions.Center;

		var body = new VerticalStackLayout { Spacing = 12, Children = { qr, link } };
		if (title is not null)
		{
			var heading = Typography.Headline(title);
			heading.HorizontalTextAlignment = TextAlignment.Center;
			SemanticProperties.SetHeadingLevel(heading, SemanticHeadingLevel.Level2);
			body.Children.Insert(0, heading);
		}
		if (hint is not null)
		{
			var note = Typography.Footnote(hint);
			note.HorizontalTextAlignment = TextAlignment.Center;
			body.Children.Add(note);
		}
		// Text and the button under it are different things: a clear gap.
		share.Margin = new Thickness(0, 12, 0, 0);
		body.Children.Add(share);
		body.Children.Add(copy);

		return Surfaces.Card(body);
	}
}

/// <summary>The one confirmation a copy needs: a tap the hand can feel.</summary>
internal static class Feedback
{
	public static Task CopiedAsync()
	{
		try
		{
			HapticFeedback.Default.Perform(HapticFeedbackType.Click);
		}
		catch (FeatureNotSupportedException)
		{
			// No haptic engine; the copy itself still happened.
		}

		return Task.CompletedTask;
	}
}
