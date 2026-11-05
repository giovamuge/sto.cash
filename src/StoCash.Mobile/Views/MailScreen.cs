using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Rules;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>
/// The console's Posta page: a group per connected email, a row per account
/// whose bank writes to it, each saying in a word where it stands, and the
/// way to connect another — the forwarding setup. Accounts are linked from
/// their own screen; an email still being set up resumes at the exact step it
/// stopped at. Below, everything forwarded, one group per email, and what
/// became of each message.
/// </summary>
internal sealed partial class MailScreen(
	MailViewModel model,
	Func<ConnectScreen> connect,
	Func<SourceDetailScreen> detail,
	Func<PaymentDetailScreen> payment
) : Screen
{
	private readonly VerticalStackLayout _page = new()
	{
		Spacing = 32,
		Padding = new Thickness(Theme.Metric.Gutter, 16, Theme.Metric.Gutter, 32),
	};

	protected override string? Heading => Strings.Web("inboxPage.title");

	internal override async ValueTask OnShownAsync()
	{
		await model.RefreshAsync();
		Render();
	}

	protected override View Build() => new ScrollView { Content = _page };

	private Task OpenConnectAsync(Guid? mailboxId)
	{
		var screen = connect();
		screen.Start(mailboxId);
		return Nav.PushAsync(this, Chrome.Detail(screen));
	}

	private void Render()
	{
		_page.Children.Clear();

		if (model.Failed)
		{
			_page.Children.Add(Notices.Error(Strings.Web("common.genericError")));
		}
		else if (model.ProbeSent)
		{
			_page.Children.Add(Notices.Success(Strings.Web("connect.verify.hint")));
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

		Inbox();
	}

	/// <summary>
	/// "Receiving" only once the bank's own mail came through; an account
	/// whose email is unfinished resumes that email's flow where it stopped.
	/// </summary>
	private View Row(
		PayoutAccountResponse account,
		NotificationSourceResponse source,
		ConnectedMailboxResponse mailbox
	)
	{
		var status = BankStatuses.Of(source, mailbox);
		var color = status switch
		{
			BankStatus.Receiving => Theme.Role.Success,
			BankStatus.Waiting => Theme.Role.Accent,
			BankStatus.Setup => Theme.Role.Warning,
			_ => Theme.Role.Tertiary,
		};

		return Rows.Row(
			account.DisplayName,
			trailing: Pills.Badge(
				Strings.Web($"email.accountStatus.{BankStatuses.Key(status)}"),
				color
			),
			tapped: () =>
				_ =
					status == BankStatus.Setup
						? OpenConnectAsync(mailbox.Id)
						: OpenAsync(account, source)
		);
	}

	private Task OpenAsync(PayoutAccountResponse account, NotificationSourceResponse source)
	{
		var screen = detail();
		screen.SourceId = source.Id;
		screen.AccountId = account.Id;
		return Nav.PushAsync(this, Chrome.Detail(screen));
	}
}
