using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>The latest requests and the recurring ones, each with its full page behind "See all".</summary>
internal sealed partial class HomeScreen
{
	private View Requests() =>
		Section(
			Strings.Web("home.requests"),
			() => Open(Ledger.All),
			model.Recent.Count == 0 ? Empty(Strings.Web("home.noRequests")) : Lines(model.Recent)
		);

	private View RecurringSection() =>
		Section(
			Strings.Web("home.recurring"),
			() => Open(Ledger.Recurring),
			Lines(model.Recurring)
		);

	/// <summary>A title, "See all" on the trailing side, the rows under them.</summary>
	private static View Section(string title, Action seeAll, View content)
	{
		var header = new Grid
		{
			Padding = new Thickness(Theme.Metric.Gutter, 0),
			ColumnDefinitions =
			[
				new ColumnDefinition(GridLength.Star),
				new ColumnDefinition(GridLength.Auto),
			],
		};
		var heading = Typography.Title3(title);
		heading.VerticalOptions = LayoutOptions.Center;
		SemanticProperties.SetHeadingLevel(heading, SemanticHeadingLevel.Level2);
		header.Add(heading, 0, 0);
		header.Add(Buttons.Plain($"{Strings.Web("home.seeAll")} ›", new Command(seeAll)), 1, 0);

		return new VerticalStackLayout { Spacing = 4, Children = { header, content } };
	}

	/// <summary>The same lines as the full pages, so a request looks the same everywhere.</summary>
	private VerticalStackLayout Lines<T>(IReadOnlyList<T> items)
		where T : class
	{
		var stack = new VerticalStackLayout();
		foreach (var item in items)
		{
			var line = PaymentRow.Build(OpenItem);
			line.BindingContext = item;
			stack.Children.Add(line);
		}
		return stack;
	}

	private void OpenItem(object item)
	{
		if (item is PaymentResponse payment)
		{
			_ = OpenPaymentAsync(payment.Id);
		}
		else if (item is ScheduleResponse recurring)
		{
			_ = OpenScheduleAsync(recurring.Id);
		}
	}

	private static View Empty(string text)
	{
		var label = Typography.Subhead(text);
		label.Margin = new Thickness(Theme.Metric.Gutter, 8);
		return label;
	}
}
