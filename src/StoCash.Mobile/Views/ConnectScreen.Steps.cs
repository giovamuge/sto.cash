using StoCash.Domain.Notifications;
using StoCash.Mobile.Client.Rules;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.Views;

/// <summary>The steps after the inbox: Google's gate, the bank, the filter, the check.</summary>
internal sealed partial class ConnectScreen
{
	private const string GmailForwarding = "https://mail.google.com/mail/u/0/#settings/fwdandpop";
	private const string GmailFilters = "https://mail.google.com/mail/u/0/#settings/filters";

	/// <summary>
	/// Google's own gate. The code Google mails to the ingest address is
	/// intercepted by StoCash and appears here by itself.
	/// </summary>
	private View ForwardStep()
	{
		var mailbox = model.Mailbox!;
		var step = new VerticalStackLayout
		{
			Spacing = 10,
			Children =
			{
				Notices.Info(Strings.Get(Strings.ConnectDesktopOnly)),
				Forms.Note($"1. {Strings.Web("connect.forward.openSettings")}"),
				Buttons.Outline(
					$"{Strings.Web("connect.forward.openGmail")} ↗",
					new Command(async () => await Launcher.Default.OpenAsync(GmailForwarding))
				),
				Forms.Note($"2. {Strings.Web("connect.forward.addAddress")}"),
				Copyable(mailbox.IngestAddress),
				Forms.Note($"3. {Strings.Web("connect.forward.waitCode")}"),
			},
		};

		if (mailbox.ForwardingConfirmationCode is { } code)
		{
			step.Children.Add(
				Surfaces.Card(
					new VerticalStackLayout
					{
						Spacing = 10,
						Children =
						{
							Surfaces.MicroLabel(Strings.Web("connect.forward.codeArrived")),
							Copyable(code, large: true),
							Forms.Note(Strings.Web("connect.forward.pasteCode")),
							Notices.Info($"⚠ {Strings.Web("connect.forward.doNotForwardAll")}"),
							Buttons.Cta(
								$"{Strings.Web("connect.forward.done")} →",
								new Command(() =>
								{
									model.ConfirmForwarding();
									Render();
								})
							),
						},
					},
					Theme.Honey
				)
			);
		}
		else
		{
			step.Children.Add(
				mailbox.ForwardingBlocked
					? Notices.Error(Strings.Web("connect.forward.blocked"))
					: Notices.Info($"● {Strings.Web("connect.forward.waiting")}")
			);
		}

		return step;
	}

	private CatalogBank? _picked;
	private bool _custom;

	/// <summary>
	/// Which bank's mail to watch. A catalog pick fills in what nobody could be
	/// expected to know — the domain it writes from, the words that mark a
	/// transfer — and leaves it editable underneath.
	/// </summary>
	private View BankStep()
	{
		_picked ??= _custom ? null : BankCatalog.SuggestFor(model.Account);
		var tiles = new List<View>();
		foreach (var bank in BankCatalog.All)
		{
			tiles.Add(
				Tiles.Build(
					null,
					bank.Name,
					null,
					() =>
					{
						_picked = bank;
						_custom = false;
						Render();
					},
					selected: _picked?.Id == bank.Id
				)
			);
		}
		tiles.Add(
			Tiles.Build(
				null,
				Strings.Web("connect.bank.other"),
				null,
				() =>
				{
					_picked = null;
					_custom = true;
					Render();
				},
				selected: _custom
			)
		);

		var step = new VerticalStackLayout
		{
			Spacing = 10,
			Children =
			{
				Surfaces.MicroLabel(Strings.Web("connect.bank.pick")),
				Tiles.Layout(tiles),
			},
		};

		if (_picked is null && !_custom)
		{
			return step;
		}

		var name = Inputs.Entry("Banca Sella");
		name.Text = _picked?.Name ?? "";
		var sender = Inputs.Entry("@banca.it", email: true);
		sender.Text = _picked?.SenderPattern ?? "";
		var keywords = Inputs.Entry("bonifico, accredito");
		keywords.Text = _picked is null
			? "bonifico, accredito"
			: string.Join(", ", _picked.ContentKeywords);

		var details = new VerticalStackLayout
		{
			Spacing = 8,
			IsVisible = _custom,
			Children =
			{
				Surfaces.MicroLabel(Strings.Web("connect.bank.sender")),
				Inputs.Field(sender),
				Forms.Note(Strings.Web("connect.bank.senderHint")),
				Surfaces.MicroLabel(Strings.Web("connect.bank.keywords")),
				Inputs.Field(keywords),
				Forms.Note(Strings.Web("connect.bank.keywordsHint")),
			},
		};

		step.Children.Add(Surfaces.MicroLabel(Strings.Web("connect.bank.name")));
		step.Children.Add(Inputs.Field(name));
		if (!_custom)
		{
			var toggle = Buttons.Outline(
				Strings.Web("connect.bank.details", ("sender", _picked!.SenderPattern)),
				new Command(() => { })
			);
			toggle.Command = new Command(() =>
			{
				details.IsVisible = true;
				toggle.IsVisible = false;
			});
			step.Children.Add(toggle);
		}
		step.Children.Add(details);
		step.Children.Add(
			Buttons.Cta(
				$"{Strings.Web("connect.bank.submit")} →",
				new Command(async () =>
				{
					if (
						string.IsNullOrWhiteSpace(name.Text)
						|| (sender.Text ?? "").Trim().Length < 3
					)
					{
						Render("connect.bank.invalid");
						return;
					}

					await DoAsync(() =>
						model.CreateSourceAsync(
							name.Text,
							sender.Text!,
							keywords.Text ?? "",
							_picked?.AmountLabel
						)
					);
				})
			)
		);

		return step;
	}

	/// <summary>
	/// The rule that forwards only this bank's notifications. Gmail imports
	/// filters on the website only, so on a phone the file is handed to the
	/// share sheet — to send to the computer, or to save in Files.
	/// </summary>
	private View FilterStep()
	{
		var source = model.Source!;
		var step = new VerticalStackLayout { Spacing = 10 };

		if (source.FilterFormat == FilterFormat.Gmail)
		{
			step.Children.Add(Notices.Info(Strings.Get(Strings.ConnectDesktopOnly)));
			step.Children.Add(Forms.Note($"1. {Strings.Web("connect.filter.gmail.download")}"));
			step.Children.Add(
				Buttons.Honey(
					$"↓ {Strings.Web("connect.filter.gmail.downloadButton")}",
					new Command(async () => await ShareFilterAsync(source.Id))
				)
			);
			step.Children.Add(Forms.Note($"2. {Strings.Web("connect.filter.gmail.open")}"));
			step.Children.Add(
				Buttons.Outline(
					$"{Strings.Web("connect.filter.gmail.openButton")} ↗",
					new Command(async () => await Launcher.Default.OpenAsync(GmailFilters))
				)
			);
			step.Children.Add(Forms.Note($"3. {Strings.Web("connect.filter.gmail.import")}"));
		}
		else
		{
			step.Children.Add(
				Forms.Note(
					Strings.Web(
						source.FilterFormat == FilterFormat.Sieve
							? "connect.filter.sieve"
							: "connect.filter.manual"
					)
				)
			);
			if (model.Filter is { } filter)
			{
				step.Children.Add(Code(filter));
			}
		}

		step.Children.Add(Notices.Info($"🔒 {Strings.Web("connect.filter.privacy")}"));
		step.Children.Add(
			Buttons.Cta(
				$"{Strings.Web("connect.filter.done")} →",
				new Command(async () => await DoAsync(model.SendProbeAsync))
			)
		);
		return step;
	}

	private View VerifyStep() =>
		new VerticalStackLayout
		{
			Spacing = 12,
			Children =
			{
				Notices.Info($"● {Strings.Web("connect.verify.waiting")}"),
				Forms.Note(Strings.Web("connect.verify.hint")),
				Buttons.Outline(
					Strings.Web("connect.verify.resend"),
					new Command(async () => await DoAsync(model.SendProbeAsync))
				),
				Buttons.Outline(
					$"← {Strings.Web("connect.verify.backToFilter")}",
					new Command(() =>
					{
						model.BackToFilter();
						_ = ReloadAsync();
					})
				),
			},
		};

	/// <summary>
	/// The end, and the two things worth doing next: ask someone for money now
	/// that it will be noticed, or add another bank to the same mailbox.
	/// </summary>
	private View DoneStep() =>
		new VerticalStackLayout
		{
			Spacing = 12,
			Children =
			{
				Notices.Success(
					Strings.Web("connect.done.message", ("bank", model.Source?.DisplayName ?? ""))
				),
				Buttons.Cta(
					$"{Strings.Web("connect.done.newRequest")} →",
					new Command(async () => await Navigation.PopToRootAsync())
				),
				Buttons.Outline(
					$"+ {Strings.Web("connect.done.anotherBank")}",
					new Command(() =>
					{
						model.AnotherBank();
						_picked = null;
						_custom = false;
						Render();
					})
				),
			},
		};

	private async Task ShareFilterAsync(Guid sourceId)
	{
		var filter = await model.Api.GetSourceFilterAsync(sourceId);
		if (filter is null)
		{
			Render("common.genericError");
			return;
		}

		var path = System.IO.Path.Combine(FileSystem.CacheDirectory, "stocash-filter.xml");
		await File.WriteAllTextAsync(path, filter);
		await Share.Default.RequestAsync(
			new ShareFileRequest
			{
				Title = Strings.Web("connect.filter.gmail.downloadButton"),
				File = new ShareFile(path, "application/xml"),
			}
		);
	}

	private static View Copyable(string text, bool large = false)
	{
		var label = new Label
		{
			Text = text,
			TextColor = Theme.Ink.Default,
			FontFamily = Theme.Type.MonoBold,
			FontSize = large ? 30 : 14,
			LineBreakMode = LineBreakMode.CharacterWrap,
			VerticalOptions = LayoutOptions.Center,
		};

		var copy = Buttons.Outline(
			Strings.Web("common.copy"),
			new Command(async () =>
			{
				await Clipboard.Default.SetTextAsync(text);
				await Feedback.CopiedAsync();
			})
		);

		var row = new Grid
		{
			ColumnSpacing = 10,
			ColumnDefinitions =
			[
				new ColumnDefinition(GridLength.Star),
				new ColumnDefinition(GridLength.Auto),
			],
		};
		row.Add(label, 0, 0);
		row.Add(copy, 1, 0);

		return new Border
		{
			BackgroundColor = Theme.Paper.P200,
			Stroke = Theme.Ink.Default,
			StrokeThickness = Theme.Metric.BorderThin,
			StrokeShape = new RoundRectangle { CornerRadius = 14 },
			Padding = 10,
			Content = row,
		};
	}

	private static View Code(string text) =>
		new Border
		{
			BackgroundColor = Theme.Ink.Default,
			StrokeShape = new RoundRectangle { CornerRadius = 14 },
			Stroke = Theme.Ink.Default,
			Padding = 12,
			Content = new VerticalStackLayout
			{
				Spacing = 8,
				Children =
				{
					Buttons.Honey(
						Strings.Web("common.copy"),
						new Command(async () => await Clipboard.Default.SetTextAsync(text))
					),
					new Label
					{
						Text = text,
						TextColor = Theme.Paper.P200,
						FontFamily = Theme.Type.Mono,
						FontSize = 11,
					},
				},
			},
		};
}
