using StoCash.Mobile.Client.Rules;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.Ui.Components;

/// <summary>
/// A link ready to send — the console's SharePanel on a phone: the link
/// itself, copy, the system share sheet (WhatsApp, Messages, Mail and every
/// other app the owner has, in one tap), and a QR for the payer standing in
/// front of them. Dark, like every output the console hands back, so it never
/// reads as another form to fill in.
/// </summary>
internal static class ShareCard
{
	public static View Build(string title, string url, string subject, string message, string? hint)
	{
		var link = new Label
		{
			Text = url,
			TextColor = Theme.Honey,
			FontFamily = Theme.Type.MonoBold,
			FontSize = 14,
			LineBreakMode = LineBreakMode.CharacterWrap,
		};
		link.GestureRecognizers.Add(
			new TapGestureRecognizer
			{
				Command = new Command(async () => await Launcher.Default.OpenAsync(url)),
			}
		);

		var copy = Buttons.Cta(
			Strings.Web("share.copyLink"),
			new Command(async () =>
			{
				await Clipboard.Default.SetTextAsync(url);
				await Feedback.CopiedAsync();
			})
		);

		var share = Buttons.Honey(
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

		var qr = new Image
		{
			Source = ImageSource.FromStream(() => new MemoryStream(LinkQr.Png(url))),
			WidthRequest = 170,
			HeightRequest = 170,
			HorizontalOptions = LayoutOptions.Center,
		};
		SemanticProperties.SetDescription(qr, Strings.Web("share.qr"));

		var body = new VerticalStackLayout
		{
			Spacing = 12,
			Padding = 16,
			Children =
			{
				link,
				new Grid
				{
					ColumnSpacing = 10,
					ColumnDefinitions =
					[
						new ColumnDefinition(GridLength.Star),
						new ColumnDefinition(GridLength.Star),
					],
					Children = { copy, share },
				},
				new Border
				{
					BackgroundColor = Theme.Paper.P50,
					StrokeShape = new RoundRectangle { CornerRadius = 14 },
					Stroke = Theme.Paper.P100,
					StrokeThickness = Theme.Metric.Border,
					Padding = 6,
					HorizontalOptions = LayoutOptions.Center,
					Content = qr,
				},
			},
		};
		Grid.SetColumn(share, 1);

		if (hint is not null)
		{
			body.Children.Insert(
				1,
				new Label
				{
					Text = hint,
					TextColor = Theme.Paper.P300,
					FontFamily = Theme.Type.Sans,
					FontSize = 12,
				}
			);
		}

		return new Border
		{
			BackgroundColor = Theme.Ink.Default,
			Stroke = Theme.Ink.Default,
			StrokeThickness = Theme.Metric.Border,
			StrokeShape = new RoundRectangle { CornerRadius = Theme.Metric.RadiusSection },
			Shadow = new Shadow
			{
				Brush = new SolidColorBrush(Theme.Honey),
				Offset = new Point(4, 4),
				Radius = 0,
				Opacity = 1f,
			},
			Content = new VerticalStackLayout
			{
				Children =
				{
					new Label
					{
						Text = title.ToUpperInvariant(),
						TextColor = Theme.Paper.P100,
						FontFamily = Theme.Type.MonoBold,
						FontSize = 11,
						CharacterSpacing = 0.08,
						Padding = new Thickness(16, 12, 16, 0),
					},
					body,
				},
			},
		};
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
