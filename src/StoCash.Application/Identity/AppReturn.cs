using System.Diagnostics.CodeAnalysis;
using StoCash.Domain.Identity;

namespace StoCash.Application.Identity;

/// <summary>
/// The return path that marks a sign-in started by the phone app, carrying
/// its S256 challenge. It rides in the attempt's own ReturnUrl — stored
/// server-side, never shown to the provider — as the Gmail grant's app return
/// does, so the attempt needs no column of its own. A browser sign-in can
/// never ask for it: <see cref="OAuthFlowService.SafeReturnUrl"/> refuses it.
/// </summary>
internal static class AppReturn
{
	private const string Prefix = "/auth/app/";

	public static string For(string challenge) => Prefix + challenge;

	public static bool IsAppReturn(string? returnUrl) =>
		returnUrl?.StartsWith(Prefix, StringComparison.Ordinal) == true;

	public static bool TryRead(string? returnUrl, [NotNullWhen(true)] out string? challenge)
	{
		challenge = IsAppReturn(returnUrl) ? returnUrl![Prefix.Length..] : null;
		return AppSignInHandoff.IsWellFormed(challenge);
	}
}
