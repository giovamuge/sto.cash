using StoCash.Domain.Schedules;
using StoCash.Mobile.Client.Rules;
using StoCash.Mobile.Services;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>
/// Two questions, one at a time: how much, what for and when; then who and
/// where to. Going back never loses what was typed, because both steps are
/// built from the same model. The link is shown on the payment's own screen
/// afterwards, where it survives leaving and coming back.
/// </summary>
internal sealed class RequestSheet(RequestViewModel model, ContactPicker contacts) : Sheet
{
	private readonly ContentView _body = new();
	private int _step;

	internal RequestViewModel Model => model;

	protected override View Build()
	{
		_ = LoadAsync();
		Render();
		return new ScrollView
		{
			Content = _body,
			Padding = new Thickness(Forms.Gutter, 20, Forms.Gutter, 32),
		};
	}

	private async Task LoadAsync()
	{
		try
		{
			await model.LoadAsync();
			if (_step == 1)
			{
				Render();
			}
		}
		catch (Exception)
		{
			// The account picker is optional; the default account is used.
		}
	}

	private void Render(string? error = null)
	{
		var page = new VerticalStackLayout
		{
			Spacing = 12,
			Children =
			{
				Header(),
				Steps.Bar(
					[
						Strings.Web("request.steps.amount"),
						Strings.Web("request.steps.who"),
						Strings.Web("request.steps.share"),
					],
					_step
				),
			},
		};

		if (error is not null)
		{
			page.Children.Add(Notices.Error(Strings.Web(error)));
		}

		page.Children.Add(_step == 0 ? AmountStep() : WhoStep());
		_body.Content = page;
	}

	private View Header()
	{
		var close = Glyphs.IconButton("✕", new Command(async () => await DismissAsync()));
		var header = new Grid
		{
			ColumnDefinitions =
			[
				new ColumnDefinition(GridLength.Star),
				new ColumnDefinition(GridLength.Auto),
			],
		};
		header.Add(Surfaces.Title(Strings.Web("request.title")), 0, 0);
		header.Add(close, 1, 0);
		return header;
	}

	private View AmountStep()
	{
		var amount = Inputs.Entry("0,00", keyboard: Keyboard.Numeric);
		amount.FontFamily = Theme.Type.MonoBold;
		amount.FontSize = 32;
		amount.Text = model.Amount;
		amount.TextChanged += (_, args) => model.Amount = args.NewTextValue ?? "";
		var amountField = Inputs.Field(amount);
		amountField.HeightRequest = 68;

		var description = Inputs.Entry(Strings.Web("request.descriptionPlaceholder"));
		description.Text = model.Description;
		description.MaxLength = 140;
		description.TextChanged += (_, args) => model.Description = args.NewTextValue ?? "";

		var date = new DatePicker
		{
			MinimumDate = DateTime.Today,
			Date = model.DueDate ?? DateTime.Today.AddDays(7),
			TextColor = Theme.Ink.Default,
			FontFamily = Theme.Type.Sans,
		};
		var dateSet = new Switch
		{
			IsToggled = model.DueDate is not null || model.Repeat is not null,
			OnColor = Theme.Moss,
		};
		date.DateSelected += (_, args) => model.DueDate = args.NewDate;
		dateSet.Toggled += (_, args) =>
		{
			model.DueDate = args.Value ? date.Date : null;
			date.IsEnabled = args.Value;
			date.Opacity = args.Value ? 1 : 0.4;
		};
		date.IsEnabled = dateSet.IsToggled;
		date.Opacity = dateSet.IsToggled ? 1 : 0.4;
		if (dateSet.IsToggled)
		{
			model.DueDate ??= date.Date;
		}

		var occurrences = Inputs.Entry("12", keyboard: Keyboard.Numeric);
		occurrences.Text = model.Occurrences;
		occurrences.TextChanged += (_, args) => model.Occurrences = args.NewTextValue ?? "";

		var recurring = model.Repeat is not null;
		var dateRow = new Grid
		{
			ColumnDefinitions =
			[
				new ColumnDefinition(GridLength.Star),
				new ColumnDefinition(GridLength.Auto),
			],
		};
		dateRow.Add(Inputs.Frame(date), 0, 0);
		if (!recurring)
		{
			dateRow.Add(dateSet, 1, 0);
		}

		var step = new VerticalStackLayout
		{
			Spacing = 8,
			Children =
			{
				Surfaces.MicroLabel(Strings.Web("request.amount")),
				amountField,
				Surfaces.MicroLabel(
					$"{Strings.Web("request.description")} ({Strings.Web("common.optional")})"
				),
				Inputs.Field(description),
				Forms.Note(Strings.Web("request.descriptionHint")),
				Surfaces.MicroLabel(Strings.Web("request.repeat.label")),
				Pills.Choice<Frequency?>(
					[
						(null, Strings.Web("request.repeat.once")),
						(Frequency.Weekly, Strings.Web("request.repeat.Weekly")),
						(Frequency.Monthly, Strings.Web("request.repeat.Monthly")),
						(Frequency.Yearly, Strings.Web("request.repeat.Yearly")),
					],
					model.Repeat,
					chosen =>
					{
						model.Repeat = chosen;
						if (chosen is not null)
						{
							model.DueDate ??= date.Date;
						}
						Render();
					}
				),
				Surfaces.MicroLabel(
					recurring ? Strings.Web("request.firstDate") : Strings.Web("request.dueDate")
				),
				dateRow,
				Forms.Note(
					recurring
						? Strings.Web("request.firstDateHint")
						: Strings.Web("request.dueDateHint")
				),
			},
		};

		if (recurring)
		{
			step.Children.Add(
				Surfaces.MicroLabel(
					$"{Strings.Web("request.occurrences")} ({Strings.Web("common.optional")})"
				)
			);
			step.Children.Add(Inputs.Field(occurrences));
			step.Children.Add(Forms.Note(Strings.Web("request.occurrencesHint")));
		}

		step.Children.Add(
			Buttons.Cta(
				$"{Strings.Web("request.next")} →",
				new Command(() =>
				{
					if (!model.FirstStepValid)
					{
						Render(
							model.ParsedAmount is null
								? "payments.amountPositive"
								: "request.errors.firstDate"
						);
						return;
					}
					_step = 1;
					Render();
				})
			)
		);

		return step;
	}

	private View WhoStep()
	{
		var summary =
			$"{Money.Format(model.ParsedAmount ?? 0, model.Currency)}"
			+ (string.IsNullOrWhiteSpace(model.Description) ? "" : $" · {model.Description.Trim()}")
			+ (
				model.Repeat is { } frequency
					? $" · {Strings.Web($"request.repeat.{frequency}")}"
					: ""
			);

		var payer = Inputs.Entry(Strings.Web("request.payerNamePlaceholder"));
		payer.Text = model.PayerName;
		payer.TextChanged += (_, args) => model.PayerName = args.NewTextValue ?? "";

		var email = Inputs.Entry("luca@example.com", email: true);
		email.Keyboard = Keyboard.Email;
		email.Text = model.PayerEmail;

		var reminders = new Switch { IsToggled = model.Reminders, OnColor = Theme.Moss };
		reminders.Toggled += (_, args) => model.Reminders = args.Value;
		var remindersHint = Forms.Note(
			Strings.Web(
				model.DueDate is null ? "request.remindersHint" : "request.remindersHintDue"
			)
		);
		var remindersRow = new VerticalStackLayout
		{
			Spacing = 4,
			IsVisible = !string.IsNullOrWhiteSpace(model.PayerEmail),
			Children =
			{
				new Grid
				{
					ColumnDefinitions =
					[
						new ColumnDefinition(GridLength.Star),
						new ColumnDefinition(GridLength.Auto),
					],
					Children =
					{
						Surfaces.Body(Strings.Web("request.reminders")),
						Column(reminders, 1),
					},
				},
				remindersHint,
			},
		};
		email.TextChanged += (_, args) =>
		{
			model.PayerEmail = args.NewTextValue ?? "";
			remindersRow.IsVisible = model.PayerEmail.Trim().Length > 0;
		};

		var pick = Buttons.Outline(
			"☎ " + Strings.Web("request.payerName"),
			new Command(async () =>
			{
				if (await contacts.PickAsync() is { } contact)
				{
					payer.Text = contact.Name;
					if (contact.Email is { } address)
					{
						email.Text = address;
					}
				}
			})
		);

		var iban = Inputs.Entry("IT60X0542811101000000123456");
		iban.Text = model.ExpectedIban;
		iban.TextChanged += (_, args) => model.ExpectedIban = args.NewTextValue ?? "";

		var step = new VerticalStackLayout
		{
			Spacing = 8,
			Children =
			{
				Buttons.Outline(
					$"{summary} — {Strings.Web("request.change")}",
					new Command(() =>
					{
						_step = 0;
						Render();
					})
				),
				Surfaces.MicroLabel(
					$"{Strings.Web("request.payerName")} ({Strings.Web("common.optional")})"
				),
				Inputs.Field(payer),
				pick,
				Forms.Note(Strings.Web("request.payerNameHint")),
				Surfaces.MicroLabel(
					$"{Strings.Web("request.payerEmail")} ({Strings.Web("common.optional")})"
				),
				Inputs.Field(email),
				remindersRow,
			},
		};

		if (model.Accounts.Count > 1)
		{
			step.Children.Add(Surfaces.MicroLabel(Strings.Web("request.account")));
			foreach (var account in model.Accounts)
			{
				step.Children.Add(
					Tiles.Build(
						Marks.Method(PayoutKinds.Of(account), 28),
						account.DisplayName,
						null,
						() =>
						{
							model.AccountId = account.Id;
							Render();
						},
						selected: model.AccountId == account.Id
					)
				);
			}
		}

		step.Children.Add(
			Surfaces.MicroLabel(
				$"{Strings.Web("request.expectedIban")} ({Strings.Web("common.optional")})"
			)
		);
		step.Children.Add(Inputs.Field(iban));
		step.Children.Add(Forms.Note(Strings.Web("request.expectedIbanHint")));

		step.Children.Add(
			Buttons.Cta(
				$"{Strings.Web(model.Repeat is null ? "request.create" : "request.createRecurring")} →",
				new Command(async () =>
				{
					var failure = await model.SubmitAsync();
					if (failure is not null)
					{
						Render(failure);
						return;
					}

					await CompleteAsync();
				})
			)
		);
		step.Children.Add(
			Buttons.Outline(
				$"← {Strings.Web("common.back")}",
				new Command(() =>
				{
					_step = 0;
					Render();
				})
			)
		);

		return step;
	}

	private static View Column(View view, int column)
	{
		Grid.SetColumn(view, column);
		return view;
	}
}
