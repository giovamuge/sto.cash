using StoCash.Mobile.Client.Rules;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.Views;

/// <summary>The fields of the edit sheet: the address and name, then what the page shows.</summary>
internal sealed partial class ProfileEditPage
{
	private CancellationTokenSource? _check;

	/// <summary>
	/// The address, folded as it is typed ("Mario Rossì" becomes mario-rossi)
	/// and checked a moment after typing stops, so "already taken" is known
	/// before saving. The full link is spelled out under the field.
	/// </summary>
	private View NameFields()
	{
		var status = Typography.Footnote(string.Empty);
		status.FontFamily = Theme.Type.SansBold;
		var host = model
			.Origin.Replace("https://", "", StringComparison.Ordinal)
			.Replace("http://", "", StringComparison.Ordinal);
		var preview = Typography.Footnote($"{host}/{model.Slug}");
		preview.FontFamily = Theme.Type.Mono;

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
			preview.Text = $"{host}/{folded}";
			await CheckAsync(folded, status);
		};
		_ = CheckAsync(model.Slug, status);

		var name = Inputs.Entry("Mario Rossi");
		name.Text = model.DisplayName;
		name.MaxLength = 70;
		name.TextChanged += (_, args) => model.DisplayName = args.NewTextValue ?? "";

		return Forms.Stack(
			Forms.Labelled(Strings.Web("link.address"), Inputs.Field(slug)),
			preview,
			status,
			Forms.Labelled(
				Typography.Sentence(Strings.Web("link.displayName")),
				Inputs.Field(name)
			),
			Forms.Note(Strings.Web("link.displayNameHint"))
		);
	}

	/// <summary>
	/// The accounts as a list with checkmarks — several may be chosen — then
	/// the message. Ticking repaints the one mark; nothing else is rebuilt.
	/// </summary>
	private View ShowFields()
	{
		var rows = model.Accounts.Select(account =>
		{
			var mark = Typography.Headline("✓", Theme.Role.Accent);
			mark.IsVisible = model.Selected.Contains(account.Id);
			var kind = PayoutKinds.Of(account);
			return Rows.Row(
				account.DisplayName,
				PayoutAccountsScreen.Summary(account, kind),
				leading: Marks.Method(kind, 30),
				trailing: mark,
				tapped: () =>
				{
					if (!model.Selected.Remove(account.Id))
					{
						model.Selected.Add(account.Id);
					}
					mark.IsVisible = model.Selected.Contains(account.Id);
				},
				chevron: false
			);
		});

		var message = Inputs.Entry(Strings.Web("link.messagePlaceholder"));
		message.Text = model.Message;
		message.MaxLength = 280;
		message.TextChanged += (_, args) => model.Message = args.NewTextValue ?? "";

		var page = new VerticalStackLayout
		{
			Spacing = 28,
			Children =
			{
				Rows.Group(Typography.Sentence(Strings.Web("link.accounts")), null, [.. rows]),
				Forms.Stack(
					Forms.Labelled(
						$"{Typography.Sentence(Strings.Web("link.message"))} ({Strings.Web("common.optional")})",
						Inputs.Field(message)
					)
				),
			},
		};

		return page;
	}
}
