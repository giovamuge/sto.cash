using System.Security.Claims;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Application.Identity;
using StoCash.Infrastructure.Persistence.Auth;

namespace StoCash.Api.Endpoints;

public static partial class AuthEndpoints
{
	/// <summary>The anonymous routes: each guesses a secret or sends a mail.</summary>
	public const string RateLimitPolicy = "auth";

	public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/auth").WithTags("Auth");

		group.MapPost("/register", RegisterAsync).RequireRateLimiting(RateLimitPolicy);
		group.MapPost("/sign-in", SignInAsync).RequireRateLimiting(RateLimitPolicy);
		group.MapGet("/verify-email", VerifyEmailAsync).RequireRateLimiting(RateLimitPolicy);
		group
			.MapPost("/resend-verification", ResendVerificationAsync)
			.RequireRateLimiting(RateLimitPolicy);
		group.MapPost("/forgot-password", ForgotPasswordAsync).RequireRateLimiting(RateLimitPolicy);
		group.MapPost("/reset-password", ResetPasswordAsync).RequireRateLimiting(RateLimitPolicy);

		group.MapPost("/sign-out", SignOutAsync).RequireAuthorization();
		group.MapPost("/sign-out-everywhere", SignOutEverywhereAsync).RequireAuthorization();
		group.MapGet("/me", MeAsync).RequireAuthorization().AllowTestMode();
		group
			.MapPut("/me", UpdateProfileAsync)
			.RequireAuthorization()
			.RequireScope(ApiScopes.Profile);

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
		UserRegistrationService registrationService,
		CancellationToken cancellationToken
	)
	{
		var registered = await registrationService.TryRegisterAsync(
			request.Email,
			request.Password,
			request.DisplayName,
			cancellationToken
		);

		if (!registered.IsValid)
		{
			return ApiProblem.Invalid(registered.Problem);
		}

		var outcome = registered.Value!;
		return outcome.Result switch
		{
			RegistrationResult.Registered => TypedResults.Created(
				$"/users/{outcome.User!.Id}",
				UserResponse.FromDomain(outcome.User)
			),
			RegistrationResult.PasswordTooWeak => ApiProblem.BadRequest(
				"password_too_weak",
				"Password must be at least 8 characters."
			),
			_ => ApiProblem.Conflict("email_taken", "That email address is already registered."),
		};
	}

	private static async Task<IResult> SignInAsync(
		SignInRequest request,
		UserSignInService signInService,
		CancellationToken cancellationToken
	)
	{
		var outcome = await signInService.SignInAsync(
			request.Email,
			request.Password,
			cancellationToken
		);

		return outcome.Result == Application.Identity.SignInResult.Success
			? TypedResults.Ok(
				new SignInResponse(outcome.SessionToken!, UserResponse.FromDomain(outcome.User!))
			)
			: TypedResults.Unauthorized();
	}

	private static async Task<IResult> SignOutAsync(
		HttpContext context,
		UserSignInService signInService,
		CancellationToken cancellationToken
	)
	{
		if (BearerCredential.TryRead(context.Request.Headers.Authorization, out var credential))
		{
			await signInService.SignOutAsync(credential, cancellationToken);
		}

		return TypedResults.NoContent();
	}

	private static async Task<IResult> SignOutEverywhereAsync(
		ClaimsPrincipal principal,
		UserSignInService signInService,
		CancellationToken cancellationToken
	)
	{
		var revoked = await signInService.SignOutEverywhereAsync(
			principal.RequireUserId(),
			cancellationToken
		);
		return TypedResults.Ok(new SignOutEverywhereResponse(revoked));
	}
}
