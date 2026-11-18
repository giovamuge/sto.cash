using StoCash.Mobile.Client;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Rules;
using StoCash.Mobile.Services;

namespace StoCash.Mobile.ViewModels;

public enum PasscodeChoice
{
	Keep,
	Set,
	Remove,
}

/// <summary>
/// The owner's permanent link — the console's /link. Holds a draft the screen
/// edits in place; the code is never read back, only whether one is set.
/// </summary>
internal sealed partial class LinkViewModel(
	StoCashApiClient api,
	ISessionFlow flow,
	PublicLinks links
)
{
	public ProfileResponse? Profile { get; private set; }

	public IReadOnlyList<PayoutAccountResponse> Accounts { get; private set; } = [];

	public string Slug { get; set; } = string.Empty;
	public string DisplayName { get; set; } = string.Empty;
	public string Message { get; set; } = string.Empty;
	public HashSet<Guid> Selected { get; } = [];
	public bool Published { get; set; } = true;
	public PasscodeChoice Passcode { get; set; }
	public string Code { get; set; } = string.Empty;

	public string Origin => links.Origin;

	public string? Link => Profile is { } profile ? links.Profile(profile.Slug) : null;

	public async Task<string?> LoadAsync()
	{
		try
		{
			var profile = api.GetProfileAsync();
			var accounts = api.ListPayoutAccountsAsync();
			var me = api.MeAsync();
			await Task.WhenAll(profile, accounts, me);

			Profile = await profile;
			Accounts = await accounts;
			var owner = await me;

			Slug = Profile?.Slug ?? LinkSlug.From(owner.DisplayName ?? owner.Email.Split('@')[0]);
			DisplayName = Profile?.DisplayName ?? owner.DisplayName ?? owner.Email.Split('@')[0];
			Message = Profile?.Message ?? string.Empty;
			Published = Profile?.IsPublished ?? true;
			Passcode = PasscodeChoice.Keep;
			Code = string.Empty;
			Selected.Clear();
			foreach (
				var id in Profile?.PayoutAccountIds ?? [.. Accounts.Select(account => account.Id)]
			)
			{
				Selected.Add(id);
			}

			return null;
		}
		catch (ApiException failure) when (failure.IsUnauthorized)
		{
			await flow.LeftAsync();
			return null;
		}
		catch (Exception)
		{
			return "common.genericError";
		}
	}

	/// <summary>Asked while typing; "current" when it is already the owner's own.</summary>
	public async Task<string> CheckAsync(string slug)
	{
		if (slug.Length < 3)
		{
			return "short";
		}

		if (slug == Profile?.Slug)
		{
			return "current";
		}

		try
		{
			var result = await api.CheckSlugAsync(slug);
			return result.Available ? "available"
				: result.Reason == "Taken" ? "taken"
				: "invalid";
		}
		catch (Exception)
		{
			return "checking";
		}
	}
}
