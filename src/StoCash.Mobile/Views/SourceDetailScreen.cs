using System.ComponentModel;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Rules;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>
/// An account's automatic detection: which email its bank's notifications
/// arrive at and where they stand, the other accounts at the same bank that
/// share it, the email's inbox and the notification formats that teach the
/// parser the bank's wording — the console's account page, detection half.
/// The bank behind it is never shown as a thing of its own.
/// </summary>
internal sealed partial class SourceDetailScreen : Screen
{
	private readonly SourceDetailViewModel _model;
	private readonly Func<PaymentDetailScreen> _payment;
	private readonly VerticalStackLayout _page = new()
	{
		Spacing = 32,
		Padding = new Thickness(Theme.Metric.Gutter, 16, Theme.Metric.Gutter, 32),
	};

	public SourceDetailScreen(SourceDetailViewModel model, Func<PaymentDetailScreen> payment)
	{
		_model = model;
		_payment = payment;
		model.PropertyChanged += Redraw;
		model.Templates.CollectionChanged += (_, _) => Render();
	}

	protected override string? Heading => Strings.Web("payoutMethods.detection.title");

	internal Guid SourceId { get; set; }

	/// <summary>The account this was opened from, which turning detection off acts on.</summary>
	internal Guid AccountId { get; set; }

	internal override ValueTask OnShownAsync() => new(_model.LoadAsync(SourceId, AccountId));

	protected override View Build() => new ScrollView { Content = _page };

	private void Redraw(object? sender, PropertyChangedEventArgs args) => Render();

	private void Render()
	{
		_page.Children.Clear();
		if (_model.Notice is { } notice)
		{
			_page.Children.Add(Notices.Info(notice));
		}

		if (_model.Source is not { } source)
		{
			return;
		}

		_page.Children.Add(Identity(source));
		_page.Children.Add(Inbox());
		_page.Children.Add(Templates());
		_page.Children.Add(Remove());
	}

	private View Identity(NotificationSourceResponse source)
	{
		var status = BankStatuses.Of(source, _model.MailboxDetails);
		var color = status switch
		{
			BankStatus.Waiting or BankStatus.Receiving => Theme.Role.Success,
			BankStatus.Setup => Theme.Role.Warning,
			_ => Theme.Role.Tertiary,
		};
		var key = BankStatuses.Key(status);
		return Rows.Group(
			null,
			_model.SharedWith.Count > 0
				? Strings.Web(
					"account.detection.shared",
					("accounts", string.Join(", ", _model.SharedWith))
				)
				: Strings.Web($"account.detection.statusHint.{key}"),
			Rows.Row(
				Typography.Sentence(Strings.Web("payoutMethods.detection.title")),
				trailing: Pills.Badge(Strings.Web($"account.detection.status.{key}"), color)
			),
			Rows.Value(
				Typography.Sentence(Strings.Web("account.detection.mailbox")),
				_model.Mailbox
			)
		);
	}
}
