using StoCash.Mobile.Client;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Services;

namespace StoCash.Mobile.ViewModels;

/// <summary>
/// The console's Settings: who is signed in and how they appear to payers, the
/// callback every payment inherits, API keys, and the two ways out.
/// </summary>
internal sealed class ProfileViewModel(StoCashApiClient api, ISessionFlow flow)
{
	public UserResponse? User { get; private set; }

	public IReadOnlyList<ApiKeyResponse> Keys { get; private set; } = [];

	/// <summary>A new key's secret, shown once and never again.</summary>
	public string? IssuedSecret { get; private set; }

	public string? Error { get; private set; }

	/// <summary>The Cloud plan; null on a self-hosted server or when the API could not say.</summary>
	public PlanResponse? Plan { get; private set; }

	public Task LoadAsync() =>
		RunAsync(async () =>
		{
			var user = api.MeAsync();
			var keys = api.ListApiKeysAsync();
			await Task.WhenAll(user, keys);
			User = await user;
			Keys = await keys;
			Plan = await PlanOrNullAsync();
		});

	/// <summary>Not knowing the plan is no reason to lose Settings.</summary>
	private async Task<PlanResponse?> PlanOrNullAsync()
	{
		try
		{
			return await api.GetPlanAsync();
		}
		catch (Exception)
		{
			return null;
		}
	}

	public Task SaveAsync(string displayName, string callbackUrl) =>
		RunAsync(async () =>
			User = await api.UpdateProfileAsync(
				displayName.Trim() is { Length: > 0 } name ? name : null,
				callbackUrl.Trim() is { Length: > 0 } url ? url : null
			)
		);

	public async Task CreateKeyAsync(string name, bool test = false)
	{
		await RunAsync(async () =>
			IssuedSecret = (await api.CreateApiKeyAsync(name.Trim(), test)).Secret
		);
		Keys = await api.ListApiKeysAsync();
	}

	public async Task RevokeKeyAsync(Guid id)
	{
		await RunAsync(() => api.RevokeApiKeyAsync(id));
		Keys = await api.ListApiKeysAsync();
	}

	public async Task SignOutAsync()
	{
		try
		{
			await api.SignOutAsync();
		}
		catch (Exception)
		{
			// Signed out locally either way; the server session expires on its own.
		}

		await flow.LeftAsync();
	}

	/// <summary>
	/// Unlike signing out, a failure is not swallowed: the person must not be
	/// sent to the sign-in screen believing their account is gone when it is not.
	/// </summary>
	public async Task DeleteAccountAsync()
	{
		try
		{
			await api.DeleteAccountAsync();
		}
		catch (Exception)
		{
			Error = "common.genericError";
			return;
		}

		await flow.LeftAsync();
	}

	public async Task SignOutEverywhereAsync()
	{
		try
		{
			await api.SignOutEverywhereAsync();
		}
		catch (Exception)
		{
			// As above: leaving locally is what the user asked for.
		}

		await flow.LeftAsync();
	}

	private async Task RunAsync(Func<Task> work)
	{
		Error = null;
		try
		{
			await work();
		}
		catch (ApiException failure) when (failure.IsUnauthorized)
		{
			await flow.LeftAsync();
		}
		catch (ApiException)
		{
			Error = "settings.callbackUrlInvalid";
		}
		catch (Exception)
		{
			Error = "common.genericError";
		}
	}
}
