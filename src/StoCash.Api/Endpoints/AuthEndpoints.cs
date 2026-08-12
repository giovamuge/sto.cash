using System.Security.Claims;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Application.Identity;
using StoCash.Infrastructure.Persistence.Auth;

namespace StoCash.Api.Endpoints;

public static class AuthEndpoints
{
	public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/auth").WithTags("Auth");

		group.MapPost("/register", RegisterAsync);
		group.MapPost("/sign-in", SignInAsync);
		group.MapGet("/verify-email", VerifyEmailAsync);
		group.MapPost("/resend-verification", ResendVerificationAsync);

		group.MapPost("/sign-out", SignOutAsync).RequireAuthorization();
		group.MapPost("/sign-out-everywhere", SignOutEverywhereAsync).RequireAuthorization();
		group.MapGet("/me", MeAsync).RequireAuthorization();

		return app;
	}

	/// <summary>
	/// Note this reports a taken address as a conflict, which confirms the
	/// address exists. That is the conventional trade for a usable sign-up
	/// form; masking it behind the success response is a one-line change here
	/// if account enumeration ever matters more than the UX.
	/// </summary>
	private static async Task<IResult> RegisterAsync(
		RegisterRequest request,
		UserRegistrationService registrationService
	)
	{
		RegistrationOutcome outcome;
		try
		{
			outcome = await registrationService.RegisterAsync(
				request.Email,
				request.Password,
				request.DisplayName
			);
		}
		catch (ArgumentException ex)
		{
			return TypedResults.BadRequest(new { error = ex.Message });
		}

		return outcome.Result switch
		{
			RegistrationResult.Registered => TypedResults.Created(
				$"/users/{outcome.User!.Id}",
				UserResponse.FromDomain(outcome.User)
			),
			RegistrationResult.PasswordTooWeak => TypedResults.BadRequest(
				new { error = "Password must be at least 8 characters." }
			),
			_ => TypedResults.Conflict(new { error = "That email address is already registered." }),
		};
	}

	private static async Task<IResult> SignInAsync(
		SignInRequest request,
		UserSignInService signInService
	)
	{
		var outcome = await signInService.SignInAsync(request.Email, request.Password);

		return outcome.Result == Application.Identity.SignInResult.Success
			? TypedResults.Ok(
				new SignInResponse(outcome.SessionToken!, UserResponse.FromDomain(outcome.User!))
			)
			: TypedResults.Unauthorized();
	}

	private static async Task<IResult> VerifyEmailAsync(
		string token,
		EmailVerificationService verificationService
	)
	{
		var result = await verificationService.RedeemAsync(token);

		return result switch
		{
			EmailVerificationResult.Verified => TypedResults.Ok(
				new { status = "verified", message = "Indirizzo email confermato." }
			),
			EmailVerificationResult.AddressChanged => TypedResults.Conflict(
				new { error = "This link was issued for a different address." }
			),
			_ => TypedResults.BadRequest(
				new { error = "This link is invalid, already used, or expired." }
			),
		};
	}

	/// <summary>
	/// Always reports success. Saying whether the address is registered, or
	/// already verified, would turn this into an account-enumeration endpoint.
	/// </summary>
	private static async Task<IResult> ResendVerificationAsync(
		ResendVerificationRequest request,
		EmailVerificationService verificationService
	)
	{
		await verificationService.ResendAsync(request.Email);
		return TypedResults.Accepted((string?)null);
	}

	private static async Task<IResult> SignOutAsync(
		HttpContext context,
		UserSignInService signInService
	)
	{
		string? header = context.Request.Headers.Authorization;
		if (header is not null && header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
		{
			await signInService.SignOutAsync(header["Bearer ".Length..].Trim());
		}

		return TypedResults.NoContent();
	}

	private static async Task<IResult> SignOutEverywhereAsync(
		ClaimsPrincipal principal,
		UserSignInService signInService
	)
	{
		var revoked = await signInService.SignOutEverywhereAsync(principal.RequireUserId());
		return TypedResults.Ok(new { revoked });
	}

	private static async Task<IResult> MeAsync(ClaimsPrincipal principal, UserStore users)
	{
		var user = await users.FindByIdAsync(principal.RequireUserId());

		return user is null
			? TypedResults.NotFound()
			: TypedResults.Ok(UserResponse.FromDomain(user));
	}
}
