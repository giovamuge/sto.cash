using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>
/// Registering a bank to watch for.
///
/// The phone creates the source in Manual format only. Gmail and Sieve filters
/// are files to download and import into a mail client, which is work that
/// belongs on a desktop — offering them here would produce a file with nowhere
/// useful to go.
/// </summary>
internal sealed class CreateSourceSheet(SourcesViewModel sources, CreateSourceViewModel form)
	: Sheet
{
	protected override View Build()
	{
		var name = Forms.Bound<CreateSourceViewModel>(
			"Intesa Sanpaolo",
			static m => m.DisplayName,
			(m, v) => m.DisplayName = v
		);
		var sender = Forms.Bound<CreateSourceViewModel>(
			"@intesasanpaolo.it",
			static m => m.Sender,
			(m, v) => m.Sender = v,
			email: true
		);
		var mailbox = Forms.Bound<CreateSourceViewModel>(
			"tu@example.com",
			static m => m.Mailbox,
			(m, v) => m.Mailbox = v,
			email: true
		);

		// The error belongs to the list's view model, which owns the call, so
		// this label binds to that rather than mirroring the message here.
		var error = Forms.Error();
		error.BindingContext = sources;
		error.SetBinding(Label.TextProperty, static (SourcesViewModel vm) => vm.Error);
		error.SetBinding(
			VisualElement.IsVisibleProperty,
			static (SourcesViewModel vm) => vm.HasError
		);

		var save = Buttons.Cta(
			$"{Strings.Get(Strings.CommonSave)} →",
			new Command(async () =>
			{
				if (await sources.CreateAsync(form.DisplayName, form.Sender, form.Mailbox))
				{
					await CompleteAsync();
				}
			})
		);

		var page = Forms.Page(
			Forms.Heading(Strings.Get(Strings.SourcesNew)),
			Forms.Labelled(Strings.Get(Strings.AccountsName), Inputs.Field(name)),
			Forms.Labelled(Strings.Get(Strings.SourcesSender), Inputs.Field(sender)),
			Forms.Labelled(Strings.Get(Strings.SourcesMailbox), Inputs.Field(mailbox)),
			error,
			save,
			Buttons.Outline(
				Strings.Get(Strings.CommonCancel),
				new Command(async () => await DismissAsync())
			)
		);

		page.BindingContext = form;
		return page;
	}
}
