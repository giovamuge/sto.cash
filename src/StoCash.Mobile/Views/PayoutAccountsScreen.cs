using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Rules;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>
/// Where the money arrives — the console's Accounts page. Adding comes first,
/// because an owner with no account cannot ask anyone for anything: paste an
/// IBAN or a payment link and the right form opens filled in, or pick one of
/// four methods. Each account then says whether payments into it are noticed
/// on their own.
/// </summary>
internal sealed class PayoutAccountsScreen(
	PayoutAccountsViewModel model,
	Func<PayoutMethodSheet> sheet,
	Func<ConnectScreen> connect
) : Screen
{
	private readonly VerticalStackLayout _accounts = new() { Spacing = 10 };

	protected override string? Heading => Strings.Web("payoutMethods.title");

	internal override ValueTask OnShownAsync() => new(model.RefreshAsync());

	protected override View Build()
	{
		model.Changed += Render;

		return new ScrollView
		{
			Content = new VerticalStackLayout
			{
				Spacing = 20,
				Padding = new Thickness(Forms.Gutter, 12, Forms.Gutter, 32),
				Children =
				{
					Forms.Note(Strings.Web("payoutMethods.subtitle")),
					Surfaces.Section(Strings.Web("payoutMethods.add.title"), QuickAdd()),
					Surfaces.Section(Strings.Web("payoutMethods.yourAccounts"), _accounts),
				},
			},
		};
	}

	/// <summary>
	/// Two doors into the same form. A paste is a complete value, so it opens
	/// the form at once; typing is not — "paypal.me/a" is a prefix — so while
	/// typing the recognised method is offered and confirmed with a tap.
	/// </summary>
	private View QuickAdd()
	{
		var hint = Forms.Note(Strings.Web("payoutMethods.quick.hint"));
		hint.FontSize = 12;

		var suggestion = Buttons.Honey(string.Empty, new Command(() => { }));
		suggestion.IsVisible = false;

		var paste = Inputs.Entry(
			Strings.Web("payoutMethods.quick.placeholder"),
			keyboard: Keyboard.Url
		);
		paste.TextChanged += async (_, args) =>
		{
			var text = args.NewTextValue ?? "";
			var detected = PayoutInput.Detect(text);
			var pasted = text.Length - (args.OldTextValue ?? "").Length > 3;

			if (detected is not null && pasted)
			{
				paste.Text = string.Empty;
				await OpenAsync(detected.Kind, detected.Value);
				return;
			}

			suggestion.IsVisible = detected is not null;
			if (detected is not null)
			{
				var method = Strings.Web(
					$"payoutMethods.kind.{PayoutMethodSheet.Key(detected.Kind)}"
				);
				suggestion.Text =
					$"{Strings.Web("payoutMethods.quick.continue", ("method", method))} →";
				suggestion.Command = new Command(async () =>
				{
					paste.Text = string.Empty;
					await OpenAsync(detected.Kind, detected.Value);
				});
			}

			hint.Text =
				text.Trim().Length > 6 && detected is null
					? Strings.Web("payoutMethods.quick.unrecognised")
					: Strings.Web("payoutMethods.quick.hint");
		};

		var tiles = Tiles.Layout([
			.. PayoutKinds.All.Select(kind =>
				(View)
					Tiles.Build(
						Marks.Method(kind, 30),
						Strings.Web($"payoutMethods.kind.{PayoutMethodSheet.Key(kind)}"),
						null,
						async () => await OpenAsync(kind, null)
					)
			),
		]);

		return new VerticalStackLayout
		{
			Spacing = 10,
			Children =
			{
				Surfaces.MicroLabel(Strings.Web("payoutMethods.quick.label")),
				Inputs.Field(paste),
				suggestion,
				hint,
				tiles,
			},
		};
	}

	private Task OpenAsync(PayoutKind kind, string? value, PayoutAccountResponse? editing = null)
	{
		var page = sheet();
		page.Prepare(kind, value, editing, model.OwnerName);
		return Present(page, model.RefreshAsync);
	}

	private void Render()
	{
		_accounts.Children.Clear();

		if (model.Error is { } error)
		{
			_accounts.Children.Add(Notices.Error(error));
		}

		if (model.Accounts.Count == 0)
		{
			_accounts.Children.Add(Forms.Note(Strings.Web("payoutMethods.empty")));
			return;
		}

		foreach (var account in model.Accounts)
		{
			_accounts.Children.Add(Card(account));
		}
	}

	private View Card(PayoutAccountResponse account)
	{
		var kind = PayoutKinds.Of(account);
		var body = new VerticalStackLayout { Spacing = 10 };

		var name = new HorizontalStackLayout
		{
			Spacing = 8,
			Children =
			{
				new Label
				{
					Text = account.DisplayName,
					TextColor = Theme.Ink.Default,
					FontFamily = Theme.Type.SansBold,
					FontSize = 16,
					VerticalOptions = LayoutOptions.Center,
				},
			},
		};
		if (account.IsDefault)
		{
			name.Children.Add(
				Pills.Badge(
					$"★ {Strings.Web("payoutMethods.default")}",
					Theme.Honey,
					Theme.Ink.Default
				)
			);
		}

		var header = new Grid
		{
			ColumnSpacing = 12,
			ColumnDefinitions =
			[
				new ColumnDefinition(GridLength.Auto),
				new ColumnDefinition(GridLength.Star),
			],
		};
		header.Add(Marks.Method(kind), 0, 0);
		header.Add(
			new VerticalStackLayout { Spacing = 2, Children = { name, Summary(account, kind) } },
			1,
			0
		);
		body.Children.Add(header);

		if (kind == PayoutKind.Bank)
		{
			body.Children.Add(Detection(account));
		}

		var actions = new HorizontalStackLayout { Spacing = 8 };
		actions.Children.Add(
			Buttons.Outline(
				Strings.Web("payoutMethods.edit"),
				new Command(async () => await OpenAsync(kind, null, account))
			)
		);
		if (!account.IsDefault)
		{
			actions.Children.Add(
				Buttons.Outline(
					$"☆ {Strings.Web("payoutMethods.makeDefault")}",
					new Command(async () => await model.SetDefaultAsync(account.Id))
				)
			);
		}
		body.Children.Add(actions);
		body.Children.Add(
			Confirm.Build(
				Strings.Web("payoutMethods.remove"),
				Strings.Web("payoutMethods.removeConfirm"),
				Strings.Web("payoutMethods.keep"),
				() => model.DeleteAsync(account.Id)
			)
		);

		return new Border
		{
			BackgroundColor = Theme.Paper.P50,
			Stroke = Theme.Ink.Default,
			StrokeThickness = Theme.Metric.BorderThin,
			StrokeShape = new RoundRectangle { CornerRadius = 16 },
			Padding = 14,
			Content = body,
		};
	}

	private static View Summary(PayoutAccountResponse account, PayoutKind kind)
	{
		if (account.Iban is { } iban)
		{
			var bank = BankDirectory.FromIban(iban)?.Name;
			return new VerticalStackLayout
			{
				Children =
				{
					new Label
					{
						Text = string.Join(
							" · ",
							new[] { bank, account.HolderName }.Where(part =>
								!string.IsNullOrEmpty(part)
							)
						),
						TextColor = Theme.Ink.I700,
						FontFamily = Theme.Type.Sans,
						FontSize = 12,
					},
					new Label
					{
						Text = IbanText.Format(iban),
						TextColor = Theme.Ink.Default,
						FontFamily = Theme.Type.Mono,
						FontSize = 12,
					},
				},
			};
		}

		var link = PaymentLinks.For(kind, PayoutKinds.HandleOf(account) ?? "");
		var label = new Label
		{
			Text = $"{PaymentLinks.Display(link)} ↗",
			TextColor = Theme.Ink.Default,
			FontFamily = Theme.Type.Mono,
			FontSize = 12,
			TextDecorations = TextDecorations.Underline,
		};
		label.GestureRecognizers.Add(
			new TapGestureRecognizer
			{
				Command = new Command(async () => await Launcher.Default.OpenAsync(link)),
			}
		);
		return label;
	}

	/// <summary>
	/// Whether money arriving here is noticed. An account with no watched sender
	/// collects payments that never reconcile, and this is the one place that
	/// says so next to the account it concerns.
	/// </summary>
	private View Detection(PayoutAccountResponse account)
	{
		var detection = model.DetectionFor(account.Id);
		if (detection.Connected.Count > 0)
		{
			return Notices.Success(
				Strings.Web(
					"payoutMethods.detection.on",
					("sources", string.Join(", ", detection.Connected))
				)
			);
		}

		var pending = detection.Pending > 0;
		return new VerticalStackLayout
		{
			Spacing = 8,
			Children =
			{
				Notices.Info(
					Strings.Web(
						pending ? "payoutMethods.detection.pending" : "payoutMethods.detection.off"
					)
				),
				Buttons.Honey(
					$"{Strings.Web(pending ? "payoutMethods.detection.resume" : "payoutMethods.detection.enable")} →",
					new Command(async () =>
					{
						var screen = connect();
						screen.Start(accountId: account.Id);
						await Navigation.PushAsync(Chrome.Detail(screen));
					})
				),
			},
		};
	}
}
