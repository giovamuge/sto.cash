using StoCash.Mobile.Client;

namespace StoCash.Mobile.ViewModels;

/// <summary>
/// What the Profile tab changes in place, without the edit sheet: the photo,
/// whether the page is visible, and its code. Each is saved as soon as it is
/// changed — a switch that needed a separate Save would not be a switch.
/// </summary>
internal sealed partial class LinkViewModel
{
	/// <summary>The profile photo's bytes, or null for the initial instead.</summary>
	public byte[]? Avatar { get; private set; }

	/// <summary>Read after the profile, only when it says there is one.</summary>
	public async Task LoadAvatarAsync()
	{
		try
		{
			Avatar = Profile is { HasAvatar: true } ? await api.GetAvatarAsync() : null;
		}
		catch (Exception)
		{
			Avatar = null;
		}
	}

	/// <summary>A JPEG the caller already scaled down. False when it was not saved.</summary>
	public async Task<bool> SetAvatarAsync(byte[] jpeg)
	{
		try
		{
			await api.SetAvatarAsync(jpeg);
			Avatar = jpeg;
			return true;
		}
		catch (Exception)
		{
			return false;
		}
	}

	public async Task<bool> RemoveAvatarAsync()
	{
		try
		{
			await api.RemoveAvatarAsync();
			Avatar = null;
			return true;
		}
		catch (Exception)
		{
			return false;
		}
	}

	/// <summary>Shows or hides the page; a message key on failure.</summary>
	public Task<string?> SetVisibleAsync(bool visible)
	{
		Published = visible;
		return SaveAsync();
	}

	/// <summary>Six digits sets or replaces the code, null removes it; a message key on failure.</summary>
	public Task<string?> SetCodeAsync(string? code)
	{
		Passcode = code is null ? PasscodeChoice.Remove : PasscodeChoice.Set;
		Code = code ?? string.Empty;
		return SaveAsync();
	}
}
