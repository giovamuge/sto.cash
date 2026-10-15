using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Rules;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>
/// One account: what payers see, whether its payments are detected, and what
/// can be done to it — edit, make default, remove — as rows rather than a
/// wall of buttons. Removing asks first, with an action sheet.
/// </summary>
internal sealed partial class AccountScreen(
	PayoutAccountsViewModel model,
	Func<PayoutMethodPage> sheet,
	Func<ConnectScreen> connect,
	Func<SourceDetailScreen> source
) : Screen
{
	private readonly VerticalStackLayout _page = new()
	{
		Spacing = 32,
		Padding = new Thickness(Theme.Metric.Gutter, 16, Theme.Metric.Gutter, 32),
	};

	internal Guid AccountId { get; set; }

	internal override async ValueTask OnShownAsync()
	{
		await Task.WhenAll(model.RefreshAsync(), ReadWalletAsync());
		Render();
	}

	protected override View Build() => new ScrollView { Content = _page };

	private void Render()
	{
		_page.Children.Clear();
		if (model.Accounts.FirstOrDefault(item => item.Id == AccountId) is not { } account)
		{
			return;
		}

		var kind = PayoutKinds.Of(account);
		Title = account.DisplayName;
		_page.Children.Add(Rows.Group(null, null, [.. Details(account, kind)]));
		if (Code(account, kind) is { } code)
		{
			_page.Children.Add(code);
		}

		_page.Children.Add(Detection(account));

		_page.Children.Add(
			Rows.Group(
				null,
				null,
				Rows.Action(Strings.Web("payoutMethods.edit"), () => _ = EditAsync(account, kind)),
				account.IsDefault
					? null
					: Rows.Action(
						Strings.Web("payoutMethods.makeDefault"),
						() => _ = DefaultAsync(account.Id)
					)
			)
		);
		_page.Children.Add(
			Rows.Group(
				null,
				null,
				Rows.Action(
					Strings.Web("payoutMethods.remove"),
					() => _ = RemoveAsync(account.Id),
					destructive: true
				)
			)
		);
	}

	/// <summary>
	/// Whether payments into this account are recognised on their own — by
	/// reading the notifications its bank or service emails. Off, the row sets
	/// it up for this account; on, it opens the bank whose emails are read.
	/// </summary>
	private View Detection(PayoutAccountResponse account)
	{
		var detection = model.DetectionFor(account.Id);
		var connected = model.ConnectedSourceFor(account.Id);
		return Rows.Group(
			null,
			connected is not null
				? Strings.Web(
					"payoutMethods.detection.on",
					("sources", string.Join(", ", detection.Connected))
				)
				: Strings.Web("payoutMethods.detection.off"),
			Rows.Row(
				Strings.Web("payoutMethods.detection.title"),
				trailing: PayoutAccountsScreen.State(detection),
				tapped: () =>
				{
					if (connected is not null)
					{
						var screen = source();
						screen.SourceId = connected.Id;
						_ = Nav.PushAsync(this, Chrome.Detail(screen));
						return;
					}

					var flow = connect();
					flow.Start(accountId: account.Id);
					_ = Nav.PushAsync(this, Chrome.Detail(flow));
				}
			)
		);
	}

	private Task EditAsync(PayoutAccountResponse account, PayoutKind kind)
	{
		var page = sheet();
		page.Prepare(kind, null, account, model.OwnerName);
		return page.ShowAsync(this);
	}

	private async Task DefaultAsync(Guid id)
	{
		await model.SetDefaultAsync(id);
		Render();
	}

	private async Task RemoveAsync(Guid id)
	{
		var remove = Strings.Web("payoutMethods.remove");
		var choice = await DisplayActionSheetAsync(
			Strings.Web("payoutMethods.removeConfirm"),
			Strings.Web("payoutMethods.keep"),
			remove
		);
		if (choice != remove)
		{
			return;
		}

		await model.DeleteAsync(id);
		await Nav.PopAsync(this);
	}
}
