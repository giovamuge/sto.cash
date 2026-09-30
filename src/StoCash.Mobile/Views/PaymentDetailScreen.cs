using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Converters;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>
/// One payment: its token at display size, what the payer did with the link,
/// and — only while it is in review — the two decisions a person can make.
/// </summary>
internal sealed class PaymentDetailScreen(PaymentDetailViewModel model) : Screen
{
	protected override string? Heading => Strings.Get(Strings.PaymentsDetail);

	internal Guid PaymentId { get; set; }

	internal override ValueTask OnShownAsync() => new(model.LoadAsync(PaymentId));

	protected override View Build()
	{
		// Display size because it is about to be read aloud or retyped into a
		// bank's reference field.
		var token = new Label
		{
			TextColor = Theme.Ink.Default,
			FontFamily = Theme.Type.MonoBold,
			FontSize = 26,
		};
		token.SetBinding(Label.TextProperty, static (PaymentDetailViewModel vm) => vm.Token);

		var amount = new Label
		{
			TextColor = Theme.Ink.Default,
			FontFamily = Theme.Type.SansBold,
			FontSize = 30,
		};
		amount.SetBinding(
			Label.TextProperty,
			static (PaymentDetailViewModel vm) => vm.Amount,
			converter: MoneyConverter.Instance
		);

		var status = new Label
		{
			TextColor = Theme.Ink.I700,
			FontFamily = Theme.Type.Mono,
			FontSize = 13,
		};
		status.SetBinding(Label.TextProperty, static (PaymentDetailViewModel vm) => vm.StatusLabel);

		var activity = new CollectionView
		{
			ItemTemplate = new DataTemplate(ActivityRow),
			SelectionMode = SelectionMode.None,
			HeightRequest = 200,
		};
		activity.SetBinding(
			ItemsView.ItemsSourceProperty,
			static (PaymentDetailViewModel vm) => vm.Activity
		);

		var error = Forms.Error();
		error.SetBinding(Label.TextProperty, static (PaymentDetailViewModel vm) => vm.Error);
		error.SetBinding(
			VisualElement.IsVisibleProperty,
			static (PaymentDetailViewModel vm) => vm.HasError
		);

		var page = Forms.Page(
			amount,
			status,
			Forms.Labelled(Strings.Get(Strings.PaymentsToken), token),
			Buttons.Outline(
				Strings.Get(Strings.CommonCopy),
				new Command(async () => await Clipboard.Default.SetTextAsync(model.Token))
			),
			error,
			Review(),
			Forms.Labelled(Strings.Get(Strings.PaymentsActivity), activity)
		);

		page.BindingContext = model;
		return page;
	}

	/// <summary>
	/// Hidden unless the payment is in review: confirming a payment that was
	/// never ambiguous is not an action anyone should be offered.
	/// </summary>
	private View Review()
	{
		var row = new VerticalStackLayout
		{
			Spacing = 10,
			Margin = new Thickness(0, 0, 0, 18),
			Children =
			{
				Buttons.Honey(Strings.Get(Strings.PaymentsConfirm), model.ConfirmCommand),
				Buttons.Outline(Strings.Get(Strings.PaymentsDismiss), model.DismissCommand),
			},
		};

		row.SetBinding(
			VisualElement.IsVisibleProperty,
			static (PaymentDetailViewModel vm) => vm.NeedsReview
		);

		return row;
	}

	private static View ActivityRow()
	{
		var kind = new Label
		{
			TextColor = Theme.Ink.Default,
			FontFamily = Theme.Type.Mono,
			FontSize = 13,
		};
		kind.SetBinding(Label.TextProperty, static (PaymentLinkEventResponse e) => e.Kind);

		var when = new Label
		{
			TextColor = Theme.Ink.I600,
			FontFamily = Theme.Type.Mono,
			FontSize = 11,
		};
		when.SetBinding(Label.TextProperty, static (PaymentLinkEventResponse e) => e.OccurredAt);

		return new VerticalStackLayout
		{
			Spacing = 2,
			Padding = new Thickness(0, 6),
			Children = { kind, when },
		};
	}
}
