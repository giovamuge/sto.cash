using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Rules;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>
/// The console's Email and Banks pages in one: a group per connected email, a
/// row per bank linked to it, each saying in a word where it stands. An email
/// still being set up resumes at the exact step it stopped at.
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

	private Task OpenConnectAsync(Guid? mailboxId, bool adding = false)
	{
		var screen = connect();
		screen.Start(mailboxId, adding: adding);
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

		_page.Children.Add(
			Rows.Group(
				null,
				Strings.Web(model.Mailboxes.Count == 0 ? "email.empty" : "email.subtitle"),
				Rows.Action($"+ {Strings.Web("email.connect")}", () => _ = OpenConnectAsync(null))
			)
		);
	}

	/// <summary>
	/// "Receiving" only once the bank's own mail came through; a bank whose
	/// email is unfinished resumes that email's flow where it stopped.
	/// </summary>
	private View Row(NotificationSourceResponse source, ConnectedMailboxResponse mailbox)
	{
		var account =
			source.PayoutAccountId is { } id && model.AccountNames.TryGetValue(id, out var name)
				? name
				: source.SenderPattern;
		var status = BankStatuses.Of(source, mailbox);
		var color = status switch
		{
			BankStatus.Receiving => Theme.Role.Success,
			BankStatus.Waiting => Theme.Role.Accent,
			BankStatus.Setup => Theme.Role.Warning,
			_ => Theme.Role.Tertiary,
		};

		return Rows.Row(
			source.DisplayName,
			account,
			trailing: Pills.Badge(Strings.Web($"banks.status.{BankStatuses.Key(status)}"), color),
			tapped: () =>
				_ = status == BankStatus.Setup ? OpenConnectAsync(mailbox.Id) : OpenAsync(source)
		);
	}

	private Task OpenAsync(NotificationSourceResponse source)
	{
		var screen = detail();
		screen.SourceId = source.Id;
		return Nav.PushAsync(this, Chrome.Detail(screen));
	}
}
