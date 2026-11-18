using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StoCash.Mobile.Client;
using StoCash.Mobile.Services;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.ViewModels;

/// <summary>
/// Source-generated observability, not reflection: every property and command
/// here exists at compile time, which is what lets the app publish AOT.
/// </summary>
internal sealed partial class SignInViewModel(
	StoCashApiClient api,
	ISessionStore session,
	ISessionFlow flow,
	ProviderSignIn providers
) : ObservableObject
{
	[ObservableProperty]
	public partial string Email { get; set; } = string.Empty;

	[ObservableProperty]
	public partial string Password { get; set; } = string.Empty;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(HasError))]
	public partial string? Error { get; set; }

	/// <summary>
	/// The condition as a property, because a compiled binding may only walk
	/// properties — an expression like `Error != null` is rejected at build
	/// time, which is the source generator doing its job.
	/// </summary>
	public bool HasError => Error is not null;

	[ObservableProperty]
	public partial bool Busy { get; set; }

	[RelayCommand]
	private async Task SubmitAsync()
	{
		if (Busy)
		{
			return;
		}

		Busy = true;
		Error = null;

		try
		{
			var result = await api.SignInAsync(Email.Trim(), Password);
			await session.WriteTokenAsync(result.Token);

			await flow.EnteredAsync();
		}
		catch (ApiException failure) when (failure.IsUnauthorized)
		{
			Error = Strings.Get(Strings.AuthFailed);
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

	/// <summary>The providers to offer; none when the API cannot be reached, which hides them.</summary>
	public async Task<IReadOnlyList<string>> LoadProvidersAsync()
	{
		try
		{
			return await api.ListAuthProvidersAsync();
		}
		catch (Exception)
		{
			return [];
		}
	}

	[RelayCommand]
	private async Task SignInWithAsync(string provider)
	{
		if (Busy)
		{
			return;
		}

		Busy = true;
		Error = null;

		try
		{
			if (await providers.SignInAsync(provider) is { } result)
			{
				await session.WriteTokenAsync(result.Token);
				await flow.EnteredAsync();
			}
		}
		catch (ApiUnavailableException)
		{
			Error = Strings.Get(Strings.CommonUnavailable);
		}
		catch (Exception)
		{
			Error = Strings.Get(Strings.AuthProviderFailed);
		}
		finally
		{
			Busy = false;
		}
	}
}
