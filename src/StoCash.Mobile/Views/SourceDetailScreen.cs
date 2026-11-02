using System.ComponentModel;
using StoCash.Domain.Notifications;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>
/// One configured bank: who it is and where it stands, the probe while it is
/// still unproven, the filter to import into the user's own mailbox, and the
/// notification formats that teach the parser this sender's wording — each
/// its own group, redrawn whenever the view model changes.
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

	protected override string? Heading => Strings.Get(Strings.SourcesDetail);

	internal Guid SourceId { get; set; }

	internal override ValueTask OnShownAsync() => new(_model.LoadAsync(SourceId));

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

		Title = source.DisplayName;
		_page.Children.Add(Identity(source));

		if (_model.IsPending)
		{
			_page.Children.Add(
				Rows.Group(
					null,
					Strings.Get(Strings.SourcesAwaitingHint),
					Rows.Action(
						Strings.Get(Strings.SourcesResendProbe),
						() => _model.ResendCommand.Execute(null)
					)
				)
			);
		}

		_page.Children.Add(Inbox());

		if (_model.Filter is { Length: > 0 } filter)
		{
			_page.Children.Add(Filter(filter));
		}

		_page.Children.Add(Templates());
		_page.Children.Add(Remove());
	}

	private View Identity(NotificationSourceResponse source)
	{
		var (key, color) = source.State switch
		{
			EmailConnectionState.Connected => (Strings.SourcesStateConnected, Theme.Role.Success),
			EmailConnectionState.Pending => (Strings.SourcesStatePending, Theme.Role.Warning),
			_ => (Strings.SourcesStateDisconnected, Theme.Role.Tertiary),
		};
		return Rows.Group(
			null,
			null,
			Rows.Row(
				Typography.Sentence(Strings.Get(Strings.SourcesStateLabel)),
				trailing: Pills.Badge(Strings.Get(key), color)
			),
			Rows.Value(Strings.Get(Strings.SourcesSenderStrip), source.SenderPattern, mono: true),
			Rows.Value(Typography.Sentence(Strings.Get(Strings.SourcesMailbox)), _model.Mailbox)
		);
	}
}
