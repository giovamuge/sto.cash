using StoCash.Domain.Mailboxes;
using StoCash.Domain.Notifications;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>
/// The console's Detection page: one group per mailbox, a row per bank it
/// brings mail for, each saying in a word where it stands. A bank still being
/// set up opens the exact step it stopped at; a connected one its details.
/// </summary>
internal sealed partial class DetectionScreen(
	DetectionViewModel model,
	Func<ConnectScreen> connect,
	Func<SourceDetailScreen> detail
) : Screen
{
	private readonly VerticalStackLayout _page = new()
	{
		Spacing = 32,
		Padding = new Thickness(Theme.Metric.Gutter, 16, Theme.Metric.Gutter, 32),
	};

	protected override string? Heading => Strings.Web("banks.title");

	internal override async ValueTask OnShownAsync()
	{
		await model.RefreshAsync();
		Render();
	}

	protected override View Build() => new ScrollView { Content = _page };

	private Task OpenConnectAsync(Guid? sourceId)
	{
		var screen = connect();
		screen.Start(sourceId: sourceId);
		return Nav.PushAsync(this, Chrome.Detail(screen));
	}

	private void Render()
	{
		_page.Children.Clear();

		if (model.Failed)
		{
			_page.Children.Add(Notices.Error(Strings.Web("common.genericError")));
		}

		foreach (var mailbox in model.Mailboxes)
		{
			_page.Children.Add(Mailbox(mailbox));
		}

		var empty = model.Sources.Count == 0 && model.Mailboxes.Count == 0;
		_page.Children.Add(
			Rows.Group(
				null,
				Strings.Web(empty ? "banks.empty" : "banks.subtitle"),
				Rows.Action($"+ {Strings.Web("banks.connect")}", () => _ = OpenConnectAsync(null))
			)
		);
	}

	private View Row(NotificationSourceResponse source)
	{
		var account =
			source.PayoutAccountId is { } id && model.AccountNames.TryGetValue(id, out var name)
				? name
				: source.SenderPattern;
		var (label, color) = source.State switch
		{
			EmailConnectionState.Connected => ("banks.state.Connected", Theme.Role.Success),
			EmailConnectionState.Pending => ("banks.finish", Theme.Role.Warning),
			_ => ("banks.state.Disconnected", Theme.Role.Tertiary),
		};

		return Rows.Row(
			source.DisplayName,
			account,
			trailing: Pills.Badge(Strings.Web(label), color),
			tapped: () => _ = OpenAsync(source)
		);
	}

	private Task OpenAsync(NotificationSourceResponse source)
	{
		if (source.State == EmailConnectionState.Pending)
		{
			return OpenConnectAsync(source.Id);
		}

		var screen = detail();
		screen.SourceId = source.Id;
		return Nav.PushAsync(this, Chrome.Detail(screen));
	}
}
