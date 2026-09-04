using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>
/// One configured bank, as the console shows it: who it is, whether the
/// forwarding filter has been proven, the filter itself to import into the
/// user's own mailbox, and the notification formats that teach the parser this
/// sender's wording.
/// </summary>
internal sealed class SourceDetailScreen(SourceDetailViewModel model) : Screen
{
	protected override string? Heading => Strings.Get(Strings.SourcesDetail);

	internal Guid SourceId { get; set; }

	internal override ValueTask OnShownAsync() => new(model.LoadAsync(SourceId));

	protected override View Build()
	{
		var name = Value(Theme.Type.SansBold, 20);
		name.SetBinding(Label.TextProperty, static (SourceDetailViewModel vm) => vm.Name);

		var sender = Value(Theme.Type.Mono, 13);
		sender.SetBinding(Label.TextProperty, static (SourceDetailViewModel vm) => vm.Sender);

		var mailbox = Value(Theme.Type.Mono, 13);
		mailbox.SetBinding(Label.TextProperty, static (SourceDetailViewModel vm) => vm.Mailbox);

		var state = Value(Theme.Type.Mono, 13);
		state.SetBinding(Label.TextProperty, static (SourceDetailViewModel vm) => vm.StateLabel);

		var page = Forms.Page(
			name,
			Forms.Labelled(Strings.Get(Strings.SourcesSenderStrip), sender),
			Forms.Labelled(Strings.Get(Strings.SourcesMailbox), mailbox),
			Forms.Labelled(Strings.Get(Strings.SourcesStateLabel), state),
			Notice(),
			Probe(),
			Filter(),
			Templates()
		);

		page.BindingContext = model;
		return page;
	}

	/// <summary>
	/// The look of a read-only value. Only the look: the binding is written at
	/// each call site, because the compiled-binding generator requires the
	/// lambda there and rejects one handed to a helper (BSG0002). Passing the
	/// getter in would quietly cost every one of these a reflection binding.
	/// </summary>
	private static Label Value(string font, double size) =>
		new()
		{
			TextColor = Theme.Ink.Default,
			FontFamily = font,
			FontSize = size,
			LineBreakMode = LineBreakMode.CharacterWrap,
		};

	private Label Notice()
	{
		var notice = Forms.Error();
		notice.SetBinding(Label.TextProperty, static (SourceDetailViewModel vm) => vm.Notice);
		notice.SetBinding(
			VisualElement.IsVisibleProperty,
			static (SourceDetailViewModel vm) => vm.HasNotice
		);

		return notice;
	}

	/// <summary>
	/// Offered only while the source is still waiting. The probe proves the
	/// user's own forwarding filter works, which is the one hop StoCash cannot
	/// check for itself.
	/// </summary>
	private View Probe()
	{
		var block = new Grid
		{
			RowDefinitions =
			[
				new RowDefinition(GridLength.Auto),
				new RowDefinition(GridLength.Auto),
			],
			Margin = new Thickness(0, 0, 0, 18),
		};

		var hint = Forms.Note(Strings.Get(Strings.SourcesAwaitingHint));
		hint.Margin = new Thickness(0, 0, 0, 10);

		var send = Buttons.Honey(Strings.Get(Strings.SourcesResendProbe), model.ResendCommand);

		block.Add(hint);
		block.Add(send);
		Grid.SetRow((BindableObject)send, 1);

		block.SetBinding(
			VisualElement.IsVisibleProperty,
			static (SourceDetailViewModel vm) => vm.IsPending
		);

		return block;
	}

	/// <summary>
	/// The filter is shown as text with a copy button rather than offered as a
	/// download: a phone has nowhere useful to put a file, and what the user
	/// does with it is paste it into a mailbox on another device.
	/// </summary>
	private View Filter()
	{
		var format = Surfaces.MicroLabel(string.Empty);
		format.SetBinding(Label.TextProperty, static (SourceDetailViewModel vm) => vm.FilterFormat);

		var body = new Label
		{
			TextColor = Theme.Ink.I700,
			FontFamily = Theme.Type.Mono,
			FontSize = 10,
			LineBreakMode = LineBreakMode.CharacterWrap,
			MaxLines = 12,
			Margin = new Thickness(0, 8, 0, 10),
		};
		body.SetBinding(Label.TextProperty, static (SourceDetailViewModel vm) => vm.Filter);

		var copy = Buttons.Outline(
			Strings.Get(Strings.CommonCopy),
			new Command(async () =>
				await Clipboard.Default.SetTextAsync(model.Filter ?? string.Empty)
			)
		);

		var note = Forms.Note(Strings.Get(Strings.SourcesForwardingNote));
		note.Margin = new Thickness(0, 10, 0, 18);

		var block = new Grid
		{
			RowDefinitions =
			[
				new RowDefinition(GridLength.Auto),
				new RowDefinition(GridLength.Auto),
				new RowDefinition(GridLength.Auto),
				new RowDefinition(GridLength.Auto),
			],
		};

		block.Add(format);
		block.Add(body);
		block.Add(copy);
		block.Add(note);
		Grid.SetRow((BindableObject)body, 1);
		Grid.SetRow((BindableObject)copy, 2);
		Grid.SetRow((BindableObject)note, 3);

		block.SetBinding(
			VisualElement.IsVisibleProperty,
			static (SourceDetailViewModel vm) => vm.HasFilter
		);

		return Forms.Labelled(Strings.Get(Strings.SourcesFilterTitle), block).Content;
	}

	private View Templates()
	{
		var list = new CollectionView
		{
			ItemTemplate = new DataTemplate(TemplateRow),
			SelectionMode = SelectionMode.None,
			HeightRequest = 160,
			EmptyView = Forms.Note(Strings.Get(Strings.SourcesTemplatesEmpty)),
		};
		list.SetBinding(
			ItemsView.ItemsSourceProperty,
			static (SourceDetailViewModel vm) => vm.Templates
		);

		return Forms.Labelled(Strings.Get(Strings.SourcesTemplates), list).Content;
	}

	private View TemplateRow()
	{
		var name = new Label
		{
			TextColor = Theme.Ink.Default,
			FontFamily = Theme.Type.SansBold,
			FontSize = 14,
			VerticalTextAlignment = TextAlignment.Center,
		};
		name.SetBinding(Label.TextProperty, static (ExtractionTemplateResponse t) => t.Name);

		var row = new Grid
		{
			ColumnDefinitions =
			[
				new ColumnDefinition(GridLength.Star),
				new ColumnDefinition(GridLength.Auto),
			],
			Padding = new Thickness(0, 8),
		};

		var delete = Buttons.Outline(
			Strings.Get(Strings.CommonDelete),
			model.DeleteTemplateCommand
		);
		delete.HeightRequest = 30;
		delete.FontSize = 11;
		delete.Padding = new Thickness(12, 0);
		delete.SetBinding(
			Button.CommandParameterProperty,
			static (ExtractionTemplateResponse t) => t.Id
		);

		row.Add(name);
		row.Add(delete);
		Grid.SetColumn((BindableObject)delete, 1);
		return row;
	}
}
