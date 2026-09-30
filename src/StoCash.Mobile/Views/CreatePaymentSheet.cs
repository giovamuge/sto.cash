using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>
/// The create form, presented as a native full-screen modal.
///
/// It owns the screen while it is open, which is why the presentation style is
/// FullScreen rather than the iOS 13 card default: a form the user is filling
/// in should not leave the ledger peeking out above it, inviting a dismissal
/// gesture halfway through typing an amount.
/// </summary>
internal sealed class CreatePaymentSheet(CreatePaymentViewModel model) : Sheet
{
	protected override View Build()
	{
		// Reporting and dismissing are the same act, so the view model is
		// handed one callback that does both — Sheet.CompleteAsync.
		model.Created = CompleteAsync;

		var amount = Inputs.Entry("120,00", keyboard: Keyboard.Numeric);
		amount.SetBinding(
			Entry.TextProperty,
			static (CreatePaymentViewModel vm) => vm.Amount,
			mode: BindingMode.TwoWay
		);

		var payer = Inputs.Entry(Strings.Get(Strings.PaymentsPayerHint));
		payer.SetBinding(
			Entry.TextProperty,
			static (CreatePaymentViewModel vm) => vm.PayerName,
			mode: BindingMode.TwoWay
		);

		var error = new Label
		{
			TextColor = Theme.Ember600,
			FontFamily = Theme.Type.SansBold,
			FontSize = 13,
		};
		error.SetBinding(Label.TextProperty, static (CreatePaymentViewModel vm) => vm.Error);
		error.SetBinding(
			VisualElement.IsVisibleProperty,
			static (CreatePaymentViewModel vm) => vm.HasError
		);

		var issued = IssuedToken();

		var close = Glyphs.IconButton("✕", new Command(async () => await DismissAsync()));
		var header = new Grid
		{
			ColumnDefinitions =
			[
				new ColumnDefinition(GridLength.Star),
				new ColumnDefinition(GridLength.Auto),
			],
		};
		header.Add(Surfaces.Title(Strings.Get(Strings.PaymentsNew)));
		header.Add(close);
		Grid.SetColumn((BindableObject)close, 1);

		// One grid, a row per line, rather than a stack holding label/field
		// pairs — the layout the performance guidance singles out as the one
		// worth flattening. Forms.Page owns that shape for every form here.
		var page = Forms.Page(
			header,
			Forms.Labelled(Strings.Get(Strings.PaymentsAmount), Inputs.Field(amount)),
			Forms.Labelled(Strings.Get(Strings.PaymentsPayer), Inputs.Field(payer)),
			error,
			Buttons.Cta($"{Strings.Get(Strings.PaymentsCreate)} →", model.SubmitCommand),
			issued
		);

		page.BindingContext = model;
		page.Padding = new Thickness(Theme.Metric.Gutter, 24);
		return page;
	}

	/// <summary>
	/// The token appears where the form was, at display size: it is about to be
	/// read aloud or retyped into a bank's reference field.
	/// </summary>
	private View IssuedToken()
	{
		var token = new Label
		{
			TextColor = Theme.Ink.Default,
			FontFamily = Theme.Type.MonoBold,
			FontSize = 26,
			HorizontalTextAlignment = TextAlignment.Center,
		};
		token.SetBinding(Label.TextProperty, static (CreatePaymentViewModel vm) => vm.IssuedToken);

		var panel = Surfaces.Card(
			new VerticalStackLayout
			{
				Spacing = 8,
				Children =
				{
					Surfaces.MicroLabel(Strings.Get(Strings.PaymentsTokenIssued)),
					token,
					Buttons.Outline(
						Strings.Get(Strings.CommonCopy),
						new Command(async () =>
							await Clipboard.Default.SetTextAsync(model.IssuedToken)
						)
					),
				},
			},
			Theme.Paper.P200
		);

		panel.SetBinding(
			VisualElement.IsVisibleProperty,
			static (CreatePaymentViewModel vm) => vm.HasToken
		);

		return panel;
	}
}
