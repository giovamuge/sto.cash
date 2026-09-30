using StoCash.Domain.Payments;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>
/// One request, as the console's payment page shows it: what it is, the link
/// to send while it is still open, when it falls due and which emails went
/// out, and — only when there is one — the decision waiting on the owner.
/// </summary>
internal sealed partial class PaymentDetailScreen(
	PaymentDetailViewModel model,
	Func<ScheduleScreen> schedule
) : Screen
{
	private readonly VerticalStackLayout _page = new() { Spacing = 16 };

	protected override string? Heading => Strings.Web("payments.title");

	internal Guid PaymentId { get; set; }

	/// <summary>Arrived straight from the request sheet: say so, once.</summary>
	internal bool JustCreated { get; set; }

	internal override async ValueTask OnShownAsync()
	{
		await model.LoadAsync(PaymentId);
		Render();
	}

	protected override View Build() =>
		new ScrollView
		{
			Content = _page,
			Padding = new Thickness(Forms.Gutter, 12, Forms.Gutter, 32),
		};

	private void Render()
	{
		_page.Children.Clear();

		if (model.Error is { } error)
		{
			_page.Children.Add(Notices.Error(Strings.Web(error)));
		}

		if (model.Payment is not { } payment)
		{
			return;
		}

		var amount = Money.Format(payment.Amount, payment.Currency);
		_page.Children.Add(
			new VerticalStackLayout
			{
				Spacing = 6,
				Children =
				{
					new Label
					{
						Text = payment.Description ?? amount,
						TextColor = Theme.Ink.Default,
						FontFamily = Theme.Type.SansBold,
						FontSize = 28,
					},
					new Label
					{
						Text = string.Join(
							" · ",
							new[]
							{
								payment.Description is null ? null : amount,
								payment.PayerName,
							}.Where(part => part is not null)
						),
						TextColor = Theme.Ink.I700,
						FontFamily = Theme.Type.Sans,
						FontSize = 14,
					},
					StatusBadge.For(payment.Status),
				},
			}
		);

		if (JustCreated)
		{
			_page.Children.Add(Notices.Success(Strings.Web("payments.createdBanner")));
		}

		if (payment.Status == PaymentStatus.Pending)
		{
			_page.Children.Add(Share(payment, amount));
		}

		if (payment.Status == PaymentStatus.NeedsReview)
		{
			_page.Children.Add(Review());
		}

		_page.Children.Add(Token(payment));
		_page.Children.Add(Collection(payment));
		_page.Children.Add(Activity());
	}

	private View Share(PaymentResponse payment, string amount) =>
		ShareCard.Build(
			Strings.Web("share.requestTitle"),
			model.Link,
			Strings.Web("share.requestSubject", ("amount", amount)),
			payment.Description is { } description
				? Strings.Web(
					"share.requestMessageFor",
					("amount", amount),
					("description", description)
				)
				: Strings.Web("share.requestMessage", ("amount", amount)),
			Strings.Web("share.requestHint")
		);

	private View Review() =>
		Surfaces.Section(
			Strings.Web("payments.reviewStrip"),
			new VerticalStackLayout
			{
				Spacing = 10,
				Children =
				{
					Forms.Note(Strings.Web("payments.review.explain")),
					Buttons.Honey(
						Strings.Web("payments.review.confirm"),
						new Command(async () =>
						{
							await model.ConfirmAsync();
							Render();
						})
					),
					Buttons.Outline(
						Strings.Web("payments.review.dismiss"),
						new Command(async () =>
						{
							await model.DismissAsync();
							Render();
						})
					),
				},
			}
		);

	private static View Token(PaymentResponse payment)
	{
		var token = new Label
		{
			Text = payment.Token,
			TextColor = Theme.Ember,
			FontFamily = Theme.Type.MonoBold,
			FontSize = 20,
			VerticalOptions = LayoutOptions.Center,
		};
		var copy = Buttons.Outline(
			Strings.Web("common.copy"),
			new Command(async () =>
			{
				await Clipboard.Default.SetTextAsync(payment.Token);
				await Feedback.CopiedAsync();
			})
		);
		var row = new Grid
		{
			ColumnDefinitions =
			[
				new ColumnDefinition(GridLength.Star),
				new ColumnDefinition(GridLength.Auto),
			],
		};
		row.Add(token, 0, 0);
		row.Add(copy, 1, 0);

		var dates = string.Join(
			"\n",
			new[]
			{
				$"{Strings.Web("payments.created")}: {Money.DateTime(payment.CreatedAt)}",
				$"{Strings.Web("payments.expires")}: {Money.DateTime(payment.ExpiresAt)}",
				payment.PaidAt is { } paid
					? $"{Strings.Web("payments.paidAt")}: {Money.DateTime(paid)}"
					: null,
			}.Where(line => line is not null)
		);

		return Surfaces.Section(
			Strings.Web("payments.token"),
			new VerticalStackLayout
			{
				Spacing = 8,
				Children =
				{
					row,
					Forms.Note(Strings.Web("payments.tokenInstructions")),
					Forms.Note(dates),
				},
			}
		);
	}
}
