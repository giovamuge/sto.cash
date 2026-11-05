using StoCash.Api.Contracts;
using StoCash.Application.Identity;

namespace StoCash.Api.Endpoints;

/// <summary>Proving the address, and asking for the link again.</summary>
public static partial class AuthEndpoints
{
	private static async Task<IResult> VerifyEmailAsync(
		string token,
		EmailVerificationService verificationService,
		CancellationToken cancellationToken
	)
	{
		var result = await verificationService.RedeemAsync(token, cancellationToken);

		return result switch
		{
			EmailVerificationResult.Verified => TypedResults.Ok(
				new VerificationResultResponse("verified", "Indirizzo email confermato.")
			),
			EmailVerificationResult.AddressChanged => ApiProblem.Conflict(
				"verification_address_changed",
				"This link was issued for a different address."
			),
			_ => ApiProblem.BadRequest(
				"verification_link_invalid",
				"This link is invalid, already used, or expired."
			),
		};
	}

	/// <summary>
	/// Always reports success. Saying whether the address is registered, or
	/// already verified, would turn this into an account-enumeration endpoint.
	/// </summary>
	private static async Task<IResult> ResendVerificationAsync(
		ResendVerificationRequest request,
		EmailVerificationService verificationService,
		CancellationToken cancellationToken
	)
	{
		await verificationService.ResendAsync(request.Email, cancellationToken);
		return TypedResults.Accepted((string?)null);
	}
}
