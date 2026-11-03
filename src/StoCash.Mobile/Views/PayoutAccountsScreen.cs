using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Rules;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>
/// Where the money arrives, as a list: one row per account saying what it is
/// and whether payments into it are noticed on their own. Everything you can
/// do to an account is on its own page, a tap away — the list stays a list.
/// Adding is the last row, and starts a short flow rather than a form here.
/// </summary>
internal sealed class PayoutAccountsScreen(
	PayoutAccountsViewModel model,
	Func<AddAccountPage> add,
	Func<AccountScreen> account
) : Screen
{
	private readonly VerticalStackLayout _page = new()
	{
		Spacing = 32,
		Padding = new Thickness(Theme.Metric.Gutter, 16, Theme.Metric.Gutter, 32),
	};

	protected override string? Heading => Strings.Web("payoutMethods.title");

	internal override ValueTask OnShownAsync() => new(model.RefreshAsync());

	protected override View Build()
	{
		model.Changed += Render;
		Render();
		return new ScrollView { Content = _page };
	}

	private void Render()
	{
		_page.Children.Clear();

		if (model.Error is { } error)
		{
			_page.Children.Add(Notices.Error(error));
		}

		_page.Children.Add(
			Rows.Group(
				null,
				Strings.Web(
					model.Accounts.Count == 0
						? "payoutMethods.subtitle"
						: "payoutMethods.add.choose"
				),
				[
					.. model.Accounts.Select(Row),
					Rows.Action(
						$"+ {Strings.Web("payoutMethods.add.title")}",
						() => _ = add().ShowAsync(this, model.OwnerName)
					),
				]
			)
		);
	}

	private View Row(PayoutAccountResponse item)
	{
		var kind = PayoutKinds.Of(item);
		var title = item.IsDefault
			? $"{item.DisplayName} · {Strings.Web("payoutMethods.default")}"
			: item.DisplayName;
		return Rows.Row(
			title,
			Summary(item, kind),
			leading: Marks.Method(kind, 30),
			trailing: State(model.DetectionFor(item.Id)),
			tapped: () =>
			{
				var screen = account();
				screen.AccountId = item.Id;
				_ = Nav.PushAsync(this, Chrome.Detail(screen));
			}
		);
	}

	/// <summary>
	/// The last four digits are what people recognise an IBAN by; the whole
	/// number is on the account's page.
	/// </summary>
	internal static string Summary(PayoutAccountResponse item, PayoutKind kind)
	{
		if (item.Iban is { Length: > 4 } iban)
		{
			var bank = BankDirectory.FromIban(iban)?.Name;
			var tail = $"•••• {iban[^4..]}";
			return bank is null ? tail : $"{bank} {tail}";
		}

		return PaymentLinks.Display(PaymentLinks.For(kind, PayoutKinds.HandleOf(item) ?? ""));
	}

	/// <summary>Whether money into an account is noticed, in a word and a color.</summary>
	internal static View State(BankStatus? detection)
	{
		var color = detection switch
		{
			BankStatus.Waiting or BankStatus.Receiving => Theme.Role.Success,
			BankStatus.Setup => Theme.Role.Warning,
			_ => Theme.Role.Tertiary,
		};
		var key = detection is { } status ? BankStatuses.Key(status) : "off";
		return Pills.Badge(Strings.Web($"payoutMethods.detection.short.{key}"), color);
	}
}
