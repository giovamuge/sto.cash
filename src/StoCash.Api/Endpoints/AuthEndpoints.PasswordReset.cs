using StoCash.Api.Contracts;
using StoCash.Application.Identity;

namespace StoCash.Api.Endpoints;

/// <summary>Asking for a reset link, and choosing the new password with it.</summary>
public static partial class AuthEndpoints
{
	/// <summary>
	/// Always accepted. Saying whether the address is registered would turn
	/// this into an account-enumeration endpoint.
	/// </summary>
	private static async Task<IResult> ForgotPasswordAsync(
		ForgotPasswordRequest request,
		PasswordResetService resets,
		CancellationToken cancellationToken
	)
	{
		await resets.RequestAsync(request.Email, cancellationToken);
		return TypedResults.Accepted((string?)null);
	}

	private static async Task<IResult> ResetPasswordAsync(
		ResetPasswordRequest request,
		PasswordResetService resets,
		CancellationToken cancellationToken
	)
	{
		var result = await resets.ResetAsync(request.Token, request.Password, cancellationToken);

		return result switch
		{
			PasswordResetResult.Reset => TypedResults.NoContent(),
			PasswordResetResult.PasswordTooWeak => ApiProblem.BadRequest(
				"password_too_weak",
				"Password must be at least 8 characters."
			),
			_ => ApiProblem.BadRequest(
				"reset_link_invalid",
				"This link is invalid, already used, or expired."
			),
		};
	}
}
