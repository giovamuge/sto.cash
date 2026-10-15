namespace StoCash.Mobile.Ui.Components;

/// <summary>
/// A destructive action asked twice, inline — the console's ConfirmSubmit. The
/// question replaces the button where it was, and "no" is the easier target;
/// a system alert would take the whole screen for one line.
/// </summary>
internal static class Confirm
{
	public static View Build(string label, string question, string keep, Func<Task> confirmed)
	{
		var host = new ContentView();

		View Ask() =>
			new VerticalStackLayout
			{
				Spacing = 8,
				Children =
				{
					new Label
					{
						Text = question,
						TextColor = Theme.Ink.Default,
						FontFamily = Theme.Type.SansBold,
						FontSize = Theme.TextSize.Footnote,
					},
					new Grid
					{
						ColumnSpacing = 10,
						ColumnDefinitions =
						[
							new ColumnDefinition(GridLength.Star),
							new ColumnDefinition(GridLength.Star),
						],
						Children =
						{
							Buttons.Outline(keep, new Command(() => host.Content = Start())),
							Column(
								Buttons.Danger(label, new Command(async () => await confirmed())),
								1
							),
						},
					},
				},
			};

		View Start() => Buttons.Outline(label, new Command(() => host.Content = Ask()));

		host.Content = Start();
		return host;
	}

	private static View Column(View view, int column)
	{
		Grid.SetColumn(view, column);
		return view;
	}
}
