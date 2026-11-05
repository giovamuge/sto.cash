using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;

namespace StoCash.Mobile.Views;

/// <summary>
/// Everything forwarded to sto.cash, under the emails: one group per email.
/// Only what the inbox keeps is shown; a bank notice's text is never stored,
/// so it cannot be shown either.
/// </summary>
internal sealed partial class MailScreen
{
	private void Inbox()
	{
		foreach (var (mailbox, entries) in model.Inboxes)
		{
			_page.Children.Add(
				new VerticalStackLayout
				{
					Spacing = 8,
					Children =
					{
						Typography.Footnote(
							$"{Strings.Web("inboxPage.listTitle")} · {mailbox.Address}"
						),
						MailboxInboxGroup.Build(
							entries,
							mailbox.IngestAddress,
							mailbox.ForwardingConfirmationUrl,
							OpenPaymentAsync,
							[
								.. model
									.Sources.Where(source =>
										source.ConnectedMailboxId == mailbox.Id
									)
									.Select(source => source.SenderPattern),
							]
						),
					},
				}
			);
		}

		if (model.Next is not null)
		{
			_page.Children.Add(
				Rows.Group(
					null,
					null,
					Rows.Action(Strings.Web("common.older"), () => _ = LoadMoreAsync())
				)
			);
		}
	}

	private async Task LoadMoreAsync()
	{
		await model.LoadMoreAsync();
		Render();
	}

	private Task OpenPaymentAsync(Guid id)
	{
		var screen = payment();
		screen.PaymentId = id;
		return Nav.PushAsync(this, Chrome.Detail(screen));
	}
}
