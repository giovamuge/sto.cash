using StoCash.Domain.Codes;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>
/// Payment codes, pushed from the Profile tab: one price per kind of order,
/// each with a link anyone can open to ask for a payment of it. Tapping a code
/// opens its sheet, with the link to copy and its settings.
/// </summary>
internal sealed class CodesScreen(CodesViewModel model, Func<CodeEditPage> edit) : Screen
{
	private readonly VerticalStackLayout _page = new()
	{
		Spacing = 28,
		Padding = new Thickness(Theme.Metric.Gutter, 8, Theme.Metric.Gutter, 40),
	};

	protected override string? Heading => Strings.Web("codes.title");

	internal override async ValueTask OnShownAsync()
	{
		await model.LoadAsync();
		Render();
	}

	protected override View Build() => new ScrollView { Content = _page };

	private void Render()
	{
		_page.Children.Clear();
		if (model.Error is { } error)
		{
			_page.Children.Add(Notices.Error(Strings.Web(error)));
		}

		_page.Children.Add(Forms.Note(Strings.Web("codes.intro")));

		var add = Rows.Action($"+ {Strings.Web("codes.newTitle")}", () => Open(null));
		_page.Children.Add(
			model.Codes.Count == 0
				? Rows.Group(null, Strings.Web("codes.empty"), add)
				: Rows.Group(
					Strings.Web("codes.listTitle"),
					null,
					[.. model.Codes.Select(Row), add]
				)
		);
	}

	private View Row(PaymentCodeResponse code) =>
		Rows.Row(
			$"{code.Code} · {code.Title}",
			$"{Strings.Web($"codes.availability.{code.Availability}")} · {Strings.Web("codes.issued", ("count", code.IssuedCount))}",
			trailing: Typography.Body(
				Money.Format(code.Amount, code.Currency),
				code.Availability == CodeAvailability.Available
					? Theme.Role.Label
					: Theme.Role.Secondary
			),
			tapped: () => Open(code)
		);

	private void Open(PaymentCodeResponse? code)
	{
		model.Edit(code);
		_ = edit().ShowAsync(this);
	}
}
