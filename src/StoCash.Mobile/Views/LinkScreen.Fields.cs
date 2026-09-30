using StoCash.Mobile.Client.Rules;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>The three groups of settings, shared by the first setup and editing.</summary>
internal sealed partial class LinkScreen
{
	private CancellationTokenSource? _check;

	/// <summary>
	/// The link name, folded as it is typed ("Mario Rossì" becomes mario-rossi)
	/// and checked against the server a moment after typing stops, so "already
	/// taken" is known before pressing save.
	/// </summary>
	private View NameFields()
	{
		var status = new Label
		{
			FontFamily = Theme.Type.SansBold,
			FontSize = 12,
			TextColor = Theme.Ink.I600,
		};
		var slug = Inputs.Entry("mario-rossi");
		slug.FontFamily = Theme.Type.MonoBold;
		slug.Text = model.Slug;
		slug.TextChanged += async (_, args) =>
		{
			var folded = LinkSlug.From(args.NewTextValue ?? "");
			if (folded != (args.NewTextValue ?? "").TrimEnd('-') && folded != args.NewTextValue)
			{
				slug.Text = folded;
				return;
			}

			model.Slug = folded;
			await CheckAsync(folded, status);
		};
		_ = CheckAsync(model.Slug, status);

		var name = Inputs.Entry("Mario Rossi");
		name.Text = model.DisplayName;
		name.MaxLength = 70;
		name.TextChanged += (_, args) => model.DisplayName = args.NewTextValue ?? "";

		return new VerticalStackLayout
		{
			Spacing = 8,
			Children =
			{
				Surfaces.MicroLabel(
					$"{Strings.Web("link.slug")} — {model.Origin.Replace("https://", "", StringComparison.Ordinal).Replace("http://", "", StringComparison.Ordinal)}/"
				),
				Inputs.Field(slug),
				status,
				Surfaces.MicroLabel(Strings.Web("link.displayName")),
				Inputs.Field(name),
				Forms.Note(Strings.Web("link.displayNameHint")),
			},
		};
	}

	private async Task CheckAsync(string slug, Label status)
	{
		_check?.Cancel();
		var mine = _check = new CancellationTokenSource();
		status.TextColor = Theme.Ink.I600;
		status.Text = Strings.Web("link.slugStatus.checking");

		try
		{
			await Task.Delay(350, mine.Token);
		}
		catch (TaskCanceledException)
		{
			return;
		}

		var verdict = await model.CheckAsync(slug);
		if (mine.IsCancellationRequested)
		{
			return;
		}

		status.Text = Strings.Web($"link.slugStatus.{verdict}");
		status.TextColor =
			verdict is "available" or "current" ? Theme.Moss
			: verdict is "taken" or "invalid" ? Theme.Ember600
			: Theme.Ink.I600;
	}

	/// <summary>Everything ticked on a first setup; the owner unticks what does not belong.</summary>
	private View ShowFields(bool withPublish)
	{
		var body = new VerticalStackLayout
		{
			Spacing = 8,
			Children = { Surfaces.MicroLabel(Strings.Web("link.accounts")) },
		};

		foreach (var account in model.Accounts)
		{
			var kind = PayoutKinds.Of(account);
			var detail = account.Iban is { } iban
				? BankDirectory.FromIban(iban)?.Name ?? IbanText.Format(iban)
				: PayoutKinds.HandleOf(account);
			body.Children.Add(
				Tiles.Build(
					Marks.Method(kind, 28),
					account.DisplayName,
					detail,
					() =>
					{
						if (!model.Selected.Remove(account.Id))
						{
							model.Selected.Add(account.Id);
						}
						Render();
					},
					selected: model.Selected.Contains(account.Id)
				)
			);
		}

		var message = Inputs.Entry(Strings.Web("link.messagePlaceholder"));
		message.Text = model.Message;
		message.MaxLength = 280;
		message.TextChanged += (_, args) => model.Message = args.NewTextValue ?? "";
		body.Children.Add(
			Surfaces.MicroLabel($"{Strings.Web("link.message")} ({Strings.Web("common.optional")})")
		);
		body.Children.Add(Inputs.Field(message));
		body.Children.Add(Forms.Note(Strings.Web("link.messageHint")));

		if (withPublish)
		{
			var published = new Switch { IsToggled = model.Published, OnColor = Theme.Moss };
			published.Toggled += (_, args) => model.Published = args.Value;
			var row = new Grid
			{
				ColumnDefinitions =
				[
					new ColumnDefinition(GridLength.Star),
					new ColumnDefinition(GridLength.Auto),
				],
			};
			row.Add(Surfaces.Body(Strings.Web("link.published")), 0, 0);
			row.Add(published, 1, 0);
			body.Children.Add(row);
		}

		return body;
	}

	/// <summary>Off by default: a link that opens is what people expect.</summary>
	private View ProtectFields()
	{
		var protectedNow =
			model.Passcode == PasscodeChoice.Set
			|| (model.Passcode == PasscodeChoice.Keep && model.Profile?.RequiresPasscode == true);
		IReadOnlyList<(PasscodeChoice, string)> options =
			model.Profile?.RequiresPasscode == true
				?
				[
					(PasscodeChoice.Keep, Strings.Web("link.passcode.keep")),
					(PasscodeChoice.Set, Strings.Web("link.passcode.change")),
					(PasscodeChoice.Remove, Strings.Web("link.passcode.remove")),
				]
				:
				[
					(PasscodeChoice.Keep, Strings.Web("link.passcode.open")),
					(PasscodeChoice.Set, Strings.Web("link.passcode.protect")),
				];

		var body = new VerticalStackLayout
		{
			Spacing = 8,
			Children =
			{
				Surfaces.MicroLabel(Strings.Web("link.passcode.title")),
				Pills.Choice(
					options,
					model.Passcode,
					chosen =>
					{
						model.Passcode = chosen;
						Render();
					}
				),
			},
		};

		if (model.Passcode == PasscodeChoice.Set)
		{
			var code = Inputs.Entry("••••••", keyboard: Keyboard.Numeric);
			code.FontFamily = Theme.Type.MonoBold;
			code.FontSize = 26;
			code.CharacterSpacing = 8;
			code.HorizontalTextAlignment = TextAlignment.Center;
			code.MaxLength = 6;
			code.Text = model.Code;
			code.TextChanged += (_, args) =>
				model.Code = new string([.. (args.NewTextValue ?? "").Where(char.IsAsciiDigit)]);
			var field = Inputs.Field(code);
			field.HeightRequest = 64;
			SemanticProperties.SetDescription(code, Strings.Web("link.passcode.label"));
			body.Children.Add(field);
		}

		body.Children.Add(
			Forms.Note(
				Strings.Web(protectedNow ? "link.passcode.protectedHint" : "link.passcode.openHint")
			)
		);
		return body;
	}
}
