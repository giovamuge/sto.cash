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
/// The console's Detection page: every connected bank under the mailbox that
/// brings its mail. A bank still being set up links back to the exact step it
/// stopped at; a connected one to its details.
/// </summary>
internal sealed class DetectionScreen(
	DetectionViewModel model,
	Func<ConnectScreen> connect,
	Func<SourceDetailScreen> detail
) : Screen
{
	private readonly VerticalStackLayout _list = new() { Spacing = 16 };

	protected override string? Heading => Strings.Web("banks.title");

	internal override async ValueTask OnShownAsync()
	{
		await model.RefreshAsync();
		Render();
	}

	protected override View Build() =>
		new ScrollView
		{
			Content = new VerticalStackLayout
			{
				Spacing = 16,
				Padding = new Thickness(Forms.Gutter, 12, Forms.Gutter, 32),
				Children =
				{
					Forms.Note(Strings.Web("banks.subtitle")),
					Buttons.Cta(
						$"+ {Strings.Web("banks.connect")}",
						new Command(async () => await OpenConnectAsync(null))
					),
					_list,
				},
			},
		};

	private Task OpenConnectAsync(Guid? sourceId)
	{
		var screen = connect();
		screen.Start(sourceId: sourceId);
		return Navigation.PushAsync(Chrome.Detail(screen));
	}

	private void Render()
	{
		_list.Children.Clear();

		if (model.Failed)
		{
			_list.Children.Add(Notices.Error(Strings.Web("common.genericError")));
		}

		if (model.Sources.Count == 0 && model.Mailboxes.Count == 0)
		{
			_list.Children.Add(Surfaces.Card(Forms.Note(Strings.Web("banks.empty"))));
			return;
		}

		foreach (var mailbox in model.Mailboxes)
		{
			var sources = model
				.Sources.Where(source => source.ConnectedMailboxId == mailbox.Id)
				.ToList();
			var body = new VerticalStackLayout { Spacing = 10 };

			body.Children.Add(
				Pills.Badge(
					Strings.Web(
						mailbox.Method == MailboxMethod.Direct
							? "banks.direct.badge"
							: "banks.forwarding.badge"
					),
					mailbox.Method == MailboxMethod.Direct ? Theme.Honey : Theme.Paper.P200,
					Theme.Ink.Default
				)
			);

			if (mailbox.Method == MailboxMethod.Direct)
			{
				var paused = model.Direct.TryGetValue(mailbox.Id, out var status) && status.Paused;
				body.Children.Add(
					paused
						? Notices.Error(Strings.Web("banks.direct.paused"))
						: Notices.Info(Strings.Web("banks.direct.healthy"))
				);
				body.Children.Add(
					Confirm.Build(
						Strings.Web("banks.direct.disconnect"),
						Strings.Web("banks.direct.disconnectConfirm"),
						Strings.Web("banks.direct.keep"),
						async () =>
						{
							await model.DisconnectAsync(mailbox.Id);
							Render();
						}
					)
				);
			}
			else if (mailbox.State == EmailConnectionState.Disconnected)
			{
				body.Children.Add(Notices.Info(Strings.Web("banks.direct.reconnectHint")));
			}

			foreach (var source in sources)
			{
				body.Children.Add(Row(source));
			}

			_list.Children.Add(Surfaces.Section(mailbox.Address, body));
		}
	}

	private View Row(NotificationSourceResponse source)
	{
		var pending = source.State == EmailConnectionState.Pending;
		var detailLine = string.Join(
			" · ",
			new[]
			{
				source.SenderPattern,
				source.PayoutAccountId is { } id && model.AccountNames.TryGetValue(id, out var name)
					? name
					: null,
			}.Where(part => part is not null)
		);

		return Tiles.Build(
			null,
			source.DisplayName,
			$"{detailLine}\n{Strings.Web($"banks.state.{source.State}")}{(pending ? $" — {Strings.Web("banks.finish")} →" : "")}",
			async () =>
			{
				if (pending)
				{
					await OpenConnectAsync(source.Id);
					return;
				}

				var screen = detail();
				screen.SourceId = source.Id;
				await Navigation.PushAsync(Chrome.Detail(screen));
			},
			selected: pending
		);
	}
}
