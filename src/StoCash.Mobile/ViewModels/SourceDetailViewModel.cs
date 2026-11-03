using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StoCash.Mobile.Client;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Services;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.ViewModels;

/// <summary>
/// An account's detection: the bank sender behind it, the email it arrives at,
/// the other accounts sharing it, and the notification formats that teach the
/// parser the bank's wording.
///
/// The loads are independent, so they go out together — the console does the
/// same thing for the same reason.
/// </summary>
internal sealed partial class SourceDetailViewModel(StoCashApiClient api, ISessionFlow flow)
	: ObservableObject
{
	private Guid _id;
	private Guid _accountId;

	/// <summary>The other accounts at the same bank on the same email, by name.</summary>
	public IReadOnlyList<string> SharedWith { get; private set; } = [];

	public ObservableCollection<ExtractionTemplateResponse> Templates { get; } = [];

	[ObservableProperty]
	public partial NotificationSourceResponse? Source { get; set; }

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(HasNotice))]
	public partial string? Notice { get; set; }

	[ObservableProperty]
	public partial string Mailbox { get; set; } = string.Empty;

	public bool HasNotice => Notice is not null;

	internal async Task LoadAsync(Guid id, Guid accountId)
	{
		_id = id;
		_accountId = accountId;
		await RefreshAsync();
	}

	private async Task RefreshAsync()
	{
		try
		{
			var source = api.GetSourceAsync(_id);
			var accounts = api.ListPayoutAccountsAsync();
			var templates = api.ListTemplatesAsync(_id);
			await Task.WhenAll(source, accounts, templates);

			SharedWith =
			[
				.. (await accounts)
					.Where(account =>
						account.NotificationSourceId == _id && account.Id != _accountId
					)
					.Select(account => account.DisplayName),
			];
			await LoadMailboxAsync((await source).ConnectedMailboxId);
			Source = await source;

			Templates.Clear();
			foreach (var template in await templates)
			{
				Templates.Add(template);
			}
		}
		catch (ApiException failure) when (failure.IsUnauthorized)
		{
			await flow.LeftAsync();
		}
		catch (Exception)
		{
			Notice = Strings.Get(Strings.CommonUnavailable);
		}
	}

	/// <summary>
	/// Takes the id rather than the template: the button lives in a
	/// DataTemplate, and a compiled binding can carry a property of the bound
	/// item but not the item itself.
	/// </summary>
	[RelayCommand]
	private async Task DeleteTemplateAsync(Guid templateId)
	{
		var template = Templates.FirstOrDefault(candidate => candidate.Id == templateId);

		if (template is null)
		{
			return;
		}

		try
		{
			await api.DeleteTemplateAsync(_id, templateId);
			Templates.Remove(template);
		}
		catch (Exception)
		{
			Notice = Strings.Get(Strings.CommonGenericError);
		}
	}
}
