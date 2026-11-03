using System.ComponentModel;
using StoCash.Domain.Notifications;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>The formats that teach the parser, and the email's inbox.</summary>
internal sealed partial class SourceDetailScreen
{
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
