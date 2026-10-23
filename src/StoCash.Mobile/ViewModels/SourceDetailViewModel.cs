using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StoCash.Domain.Notifications;
using StoCash.Mobile.Client;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Services;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.ViewModels;

/// <summary>
/// One configured bank: whether its filter has been proven to work, the filter
/// itself to import into the user's own mailbox, and the notification formats
/// that teach the parser this sender's wording.
///
/// The three loads are independent, so they go out together — the console does
/// the same thing for the same reason.
/// </summary>
internal sealed partial class SourceDetailViewModel(StoCashApiClient api, ISessionFlow flow)
	: ObservableObject
{
	private Guid _id;

	public ObservableCollection<ExtractionTemplateResponse> Templates { get; } = [];

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(Name))]
	[NotifyPropertyChangedFor(nameof(Sender))]
	[NotifyPropertyChangedFor(nameof(StateLabel))]
	[NotifyPropertyChangedFor(nameof(IsPending))]
	[NotifyPropertyChangedFor(nameof(FilterFormat))]
	public partial NotificationSourceResponse? Source { get; set; }

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(HasFilter))]
	public partial string? Filter { get; set; }

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(HasNotice))]
	public partial string? Notice { get; set; }

	public string Name => Source?.DisplayName ?? string.Empty;

	public string Sender => Source?.SenderPattern ?? string.Empty;

	[ObservableProperty]
	public partial string Mailbox { get; set; } = string.Empty;

	public string StateLabel => Source?.State.ToString() ?? string.Empty;

	public string FilterFormat => Source?.FilterFormat.ToString() ?? string.Empty;

	/// <summary>
	/// Only a source still waiting on its probe offers to send another. A
	/// connected source has already proven the round trip.
	/// </summary>
	public bool IsPending => Source?.State == EmailConnectionState.Pending;

	public bool HasFilter => !string.IsNullOrWhiteSpace(Filter);

	public bool HasNotice => Notice is not null;

	internal async Task LoadAsync(Guid id)
	{
		_id = id;
		await RefreshAsync();
	}

	private async Task RefreshAsync()
	{
		try
		{
			var source = api.GetSourceAsync(_id);
			var filter = api.GetSourceFilterAsync(_id);
			var templates = api.ListTemplatesAsync(_id);
			await Task.WhenAll(source, filter, templates);

			Source = await source;
			Filter = await filter;
			Mailbox = (await api.GetMailboxAsync(Source.ConnectedMailboxId)).Address;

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
	/// Sends the probe again. It proves the user's own forwarding filter
	/// works; nothing here can verify that on its own, which is why the state
	/// only moves when the probe comes back through the mailbox.
	/// </summary>
	[RelayCommand]
	private async Task ResendAsync()
	{
		Notice = null;

		try
		{
			Source = await api.SendProbeAsync(_id);
			Notice = Strings.Get(Strings.SourcesProbeSent);
		}
		catch (Exception)
		{
			Notice = Strings.Get(Strings.CommonGenericError);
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
