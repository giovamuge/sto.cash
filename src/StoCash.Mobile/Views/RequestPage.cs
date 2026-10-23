using Microsoft.Maui.Controls.PlatformConfiguration;
using Microsoft.Maui.Controls.PlatformConfiguration.iOSSpecific;
using StoCash.Mobile.Services;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;
using Entry = Microsoft.Maui.Controls.Entry;
using Page = Microsoft.Maui.Controls.Page;

namespace StoCash.Mobile.Views;

/// <summary>
/// A request starts the way Apple Cash does: the amount, large, with the
/// keypad already up, and one line for what it is for. Nothing else is on
/// screen; Next, in the bar, waits for an amount. The rest — who, when,
/// where to — is the next page of the same sheet
/// (<see cref="RequestDetailsPage"/>), pushed, so its Back button is the only
/// step indicator there is.
///
/// The screen underneath reads what was created from <see cref="Model"/>
/// when it reappears.
/// </summary>
internal sealed class RequestPage : ContentPage
{
	private readonly RequestViewModel model;
	private readonly ContactPicker contacts;
	private readonly Entry _amount;
	private readonly BarButton _next;

	public RequestPage(RequestViewModel model, ContactPicker contacts)
	{
		// A sheet, declared by the page itself — honoured by the native
		// presentation on iOS (NativeModal), ignored elsewhere.
		On<iOS>().SetModalPresentationStyle(UIModalPresentationStyle.PageSheet);
		this.model = model;
		this.contacts = contacts;
		BackgroundColor = Theme.Role.Background;
		Title = Strings.Web("request.title");

		_ = LoadAsync();
		_next = new BarButton(this, Strings.Web("request.next"), NextAsync, text: true)
		{
			IsEnabled = model.ParsedAmount is not null,
		};
		_amount = AmountEntry();
		Content = Body();
		// After the sheet has finished rising, or the keypad animates against it.
		Appearing += (_, _) =>
			Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(350), () => _amount.Focus());
	}

	internal RequestViewModel Model => model;

	/// <summary>Presented over <paramref name="from"/>, in its own bar with Cancel.</summary>
	internal Task ShowAsync(Page from) => Nav.PresentAsync(from, this, HasChanges);

	/// <summary>Leaving now would throw away something typed.</summary>
	private bool HasChanges() =>
		model.CreatedPayment is null
		&& model.CreatedSchedule is null
		&& (
			model.Amount.Length > 0
			|| model.Description.Length > 0
			|| model.PayerName.Length > 0
			|| model.PayerEmail.Length > 0
		);

	private async Task LoadAsync()
	{
		try
		{
			await model.LoadAsync();
		}
		catch (Exception)
		{
			// The account choice is optional; the default account is used.
		}
	}

	/// <summary>
	/// The amount is drawn by a label and typed into a field nobody sees: a
	/// label is sized to its text and centred with the currency after it, as Money writes it,
	/// which a text field is not. Tapping the figure brings the keypad back.
	/// </summary>
	private View Body()
	{
		var figure = Typography.Title1(string.Empty);
		figure.FontSize = Theme.TextSize.Display;
		figure.HorizontalTextAlignment = TextAlignment.Center;
		figure.LineBreakMode = LineBreakMode.NoWrap;
		// The figure in the amounts' mono face, the currency after it smaller
		// and in the text face: a mono space before it would read as a gap.
		var number = new Span { FontFamily = Theme.Type.MonoBold };
		var currency = new Span
		{
			Text = model.Currency == "EUR" ? " €" : $" {model.Currency}",
			FontFamily = Theme.Type.SansBold,
			FontSize = Theme.TextSize.Display * 0.6,
		};
		figure.FormattedText = new FormattedString { Spans = { number, currency } };
		void Draw()
		{
			var typed = model.Amount.Length > 0;
			number.Text = typed ? model.Amount : "0";
			figure.TextColor = typed ? Theme.Role.Label : Theme.Role.Tertiary;
		}
		Draw();
		_amount.TextChanged += (_, args) =>
		{
			model.Amount = args.NewTextValue ?? "";
			_next.IsEnabled = model.ParsedAmount is not null;
			Draw();
		};
		figure.GestureRecognizers.Add(
			new TapGestureRecognizer { Command = new Command(() => _amount.Focus()) }
		);

		var what = Inputs.Entry(Strings.Web("request.whatFor"));
		what.HorizontalTextAlignment = TextAlignment.Center;
		what.Text = model.Description;
		what.MaxLength = 140;
		what.ReturnType = ReturnType.Next;
		what.TextChanged += (_, args) => model.Description = args.NewTextValue ?? "";
		what.Completed += async (_, _) => await NextAsync();

		return new VerticalStackLayout
		{
			Padding = new Thickness(Theme.Metric.Gutter, 56, Theme.Metric.Gutter, 0),
			Spacing = 8,
			Children = { _amount, figure, what },
		};
	}

	private Entry AmountEntry()
	{
		var entry = Inputs.Entry(string.Empty, keyboard: Keyboard.Numeric);
		entry.Text = model.Amount;
		entry.Opacity = 0.01;
		entry.HeightRequest = 1;
		SemanticProperties.SetDescription(entry, Strings.Web("request.amount"));
		return entry;
	}

	private Task NextAsync() =>
		model.ParsedAmount is null
			? Task.CompletedTask
			: Nav.PushAsync(this, new RequestDetailsPage(model, contacts));
}
