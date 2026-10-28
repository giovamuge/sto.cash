using System.ComponentModel;
using StoCash.Domain.Notifications;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>The filter to import, and the formats that teach the parser.</summary>
internal sealed partial class SourceDetailScreen
{
	/// <summary>
	/// Shown as text with Copy rather than offered as a download: a phone has
	/// nowhere useful to put a file, and what the user does with it is paste
	/// it into a mailbox on another device.
	/// </summary>
	private static View Filter(string filter)
	{
		var text = Typography.Footnote(filter, Theme.Role.Secondary);
		text.FontFamily = Theme.Type.Mono;
		text.LineBreakMode = LineBreakMode.CharacterWrap;
		text.MaxLines = 10;
		var copy = Buttons.Plain(
			Strings.Get(Strings.CommonCopy),
			new Command(async () =>
			{
				await Clipboard.Default.SetTextAsync(filter);
				await Feedback.CopiedAsync();
			})
		);

		return Rows.Group(
			Strings.Get(Strings.SourcesFilterTitle),
			Strings.Get(Strings.SourcesForwardingNote),
			new VerticalStackLayout
			{
				Spacing = 8,
				Padding = new Thickness(16, 12, 16, 4),
				BackgroundColor = Theme.Role.Surface,
				Children = { text, copy },
			}
		);
	}

	private View Templates() =>
		Rows.Group(
			Strings.Get(Strings.SourcesTemplates),
			Strings.Get(Strings.SourcesTemplatesHint),
			_model.Templates.Count == 0
				?
				[
					Rows.Row(
						Strings.Get(Strings.SourcesTemplatesEmpty),
						titleColor: Theme.Role.Secondary
					),
				]
				:
				[
					.. _model.Templates.Select(template =>
						Rows.Row(
							template.Name,
							tapped: () => _ = DeleteAsync(template),
							chevron: false
						)
					),
				]
		);

	private async Task DeleteAsync(ExtractionTemplateResponse template)
	{
		var delete = Strings.Get(Strings.CommonDelete);
		var choice = await DisplayActionSheetAsync(
			template.Name,
			Strings.Get(Strings.CommonCancel),
			delete
		);
		if (choice == delete)
		{
			_model.DeleteTemplateCommand.Execute(template.Id);
		}
	}

	/// <summary>The mailbox's sto.cash inbox: what arrived, and what became of it.</summary>
	private View Inbox() =>
		MailboxInboxGroup.Build(
			_model.Inbox,
			_model.MailboxDetails?.IngestAddress,
			_model.MailboxDetails?.ForwardingConfirmationUrl,
			id =>
			{
				var screen = _payment();
				screen.PaymentId = id;
				return Nav.PushAsync(this, Chrome.Detail(screen));
			}
		);
}
