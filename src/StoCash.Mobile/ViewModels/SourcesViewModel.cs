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
/// The senders whose mail is worth reading. Registering one is what ties an
/// incoming notification to an account — without it a tokenless notification
/// cannot be attributed to anyone and reconciliation refuses to guess.
/// </summary>
internal sealed partial class SourcesViewModel(StoCashApiClient api, ISessionFlow flow)
	: ObservableObject
{
	public ObservableCollection<NotificationSourceResponse> Sources { get; } = [];

	[ObservableProperty]
	public partial bool Busy { get; set; }

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(HasError))]
	public partial string? Error { get; set; }

	[ObservableProperty]
	public partial bool Loaded { get; set; }

	public bool HasError => Error is not null;

	public bool IsEmpty => Loaded && Sources.Count == 0;

	[RelayCommand]
	internal async Task RefreshAsync()
	{
		if (Busy)
		{
			return;
		}

		Busy = true;
		Error = null;

		try
		{
			var sources = await api.ListSourcesAsync();

			Sources.Clear();
			foreach (var source in sources)
			{
				Sources.Add(source);
			}

			Loaded = true;
			OnPropertyChanged(nameof(IsEmpty));
		}
		catch (ApiException failure) when (failure.IsUnauthorized)
		{
			await flow.LeftAsync();
		}
		catch (ApiUnavailableException)
		{
			Error = Strings.Get(Strings.CommonUnavailable);
		}
		catch (Exception)
		{
			Error = Strings.Get(Strings.CommonGenericError);
		}
		finally
		{
			Busy = false;
		}
	}

	/// <summary>
	/// Creating a source needs a mailbox to send the verification probe to,
	/// and a sender pattern to watch for. Manual is the format the phone
	/// offers: the Gmail and Sieve files are downloads, which belong on the
	/// web console where they can be saved and imported.
	/// </summary>
	internal async Task<bool> CreateAsync(string displayName, string sender, string mailbox)
	{
		try
		{
			await api.CreateSourceAsync(
				new CreateNotificationSourceRequest(
					displayName.Trim(),
					sender.Trim(),
					null,
					FilterFormat.Manual,
					mailbox.Trim()
				)
			);

			await RefreshAsync();
			return true;
		}
		catch (ApiUnavailableException)
		{
			Error = Strings.Get(Strings.CommonUnavailable);
			return false;
		}
		catch (Exception)
		{
			Error = Strings.Get(Strings.CommonGenericError);
			return false;
		}
	}
}
