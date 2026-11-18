using StoCash.Api.Contracts;
using StoCash.Application.Identity;

namespace StoCash.Api.Endpoints;

/// <summary>The phone app collecting the sign-in it started in the system browser.</summary>
public static partial class ExternalAuthEndpoints
{
	/// <summary>
	/// Trades the handoff code from the <c>stocash://auth</c> link, with the
	/// verifier only the app holds, for a session. Every refusal reads the
	/// same, as for a callback.
	/// </summary>
	private static async Task<IResult> ExchangeAsync(
		AppSignInExchangeRequest request,
		AppSignInService appSignIn,
		CancellationToken cancellationToken
	)
	{
		var outcome = await appSignIn.ExchangeAsync(
			request.Code,
			request.Verifier,
			cancellationToken
		);

		return outcome is { SessionToken: { } token, User: { } user }
			? TypedResults.Ok(new SignInResponse(token, UserResponse.FromDomain(user)))
			: ApiProblem.BadRequest(
				"invalid_handoff",
				"The sign-in could not be collected. Start it again from the app."
			);
	}
}
