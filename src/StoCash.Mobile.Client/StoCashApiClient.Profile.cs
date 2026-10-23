using System.Net.Http.Json;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Json;

namespace StoCash.Mobile.Client;

/// <summary>The owner's public link, sto.cash/{slug}.</summary>
public sealed partial class StoCashApiClient
{
	/// <summary>Null before one is set up — the normal first state, not an error.</summary>
	public async Task<ProfileResponse?> GetProfileAsync(
		CancellationToken cancellationToken = default
	)
	{
		try
		{
			return await GetAsync(
					"/profile",
					StoCashJsonContext.Default.ProfileResponse,
					cancellationToken
				)
				.ConfigureAwait(false);
		}
		catch (ApiException failure) when (failure.IsNotFound)
		{
			return null;
		}
	}

	/// <summary>Creates the profile on first save, edits it after. Conflict means the slug is taken.</summary>
	public Task<ProfileResponse> SaveProfileAsync(
		SaveProfileRequest request,
		CancellationToken cancellationToken = default
	) =>
		WriteAsync(
			HttpMethod.Put,
			"/profile",
			request,
			StoCashJsonContext.Default.SaveProfileRequest,
			StoCashJsonContext.Default.ProfileResponse,
			cancellationToken
		);

	/// <summary>Six digits to set or replace the code; null removes it.</summary>
	public Task SetProfilePasscodeAsync(
		string? passcode,
		CancellationToken cancellationToken = default
	) =>
		CommandAsync(
			HttpMethod.Put,
			"/profile/passcode",
			JsonContent.Create(
				new SetPasscodeRequest(passcode),
				StoCashJsonContext.Default.SetPasscodeRequest
			),
			cancellationToken
		);

	public Task<SlugAvailabilityResponse> CheckSlugAsync(
		string slug,
		CancellationToken cancellationToken = default
	) =>
		GetAsync(
			$"/profile/slug-availability?slug={Uri.EscapeDataString(slug)}",
			StoCashJsonContext.Default.SlugAvailabilityResponse,
			cancellationToken
		);

	/// <summary>
	/// Deletes the account and everything it owns. Only a session may do it —
	/// the API refuses an API key — and there is no undo.
	/// </summary>
	public Task DeleteAccountAsync(CancellationToken cancellationToken = default) =>
		CommandAsync(HttpMethod.Delete, "/auth/me", null, cancellationToken);
}
