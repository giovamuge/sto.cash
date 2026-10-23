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
	private readonly VerticalStackLayout _page = new()
	{
		Spacing = 28,
		Padding = new Thickness(Theme.Metric.Gutter, 8, Theme.Metric.Gutter, 32),
	};

	internal Guid PaymentId { get; set; }

	/// <summary>Arrived straight from the request sheet: say so, once.</summary>
	internal bool JustCreated { get; set; }

	internal override async ValueTask OnShownAsync()
	{
		await model.LoadAsync(PaymentId);
		Render();
	}

	protected override View Build() => new ScrollView { Content = _page };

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
		Title = payment.Description ?? payment.PayerName ?? payment.Token;
		_page.Children.Add(Summary(payment, amount));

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

		_page.Children.Add(Details(payment));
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

	/// <summary>The one decision waiting on the owner, with the preferred answer filled.</summary>
	private View Review()
	{
		var dismiss = Buttons.Plain(
			Typography.Sentence(Strings.Web("payments.review.dismiss")),
			new Command(async () =>
			{
				await model.DismissAsync();
				Render();
			})
		);
		dismiss.HorizontalOptions = LayoutOptions.Center;
		return Surfaces.Card(
			new VerticalStackLayout
			{
				Spacing = 12,
				Children =
				{
					Typography.Headline(Strings.Web("payments.reviewTitle"), Theme.Role.Danger),
					Typography.Subhead(Strings.Web("payments.review.explain")),
					Buttons.Cta(
						Typography.Sentence(Strings.Web("payments.review.confirm")),
						new Command(async () =>
						{
							await model.ConfirmAsync();
							Render();
						})
					),
					dismiss,
				},
			}
		);
	}
}
