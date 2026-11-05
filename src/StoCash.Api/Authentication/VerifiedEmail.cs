namespace StoCash.Api.Authentication;

/// <summary>
/// Creating something that involves money — a payment request, a recurring
/// one, a payout account — takes an account whose address is proven: that is
/// what verification is for (owner's decision, 2026-11-03). The rest of the
/// console stays open, so a new owner can look around before the link lands.
///
/// Refused with a problem of its own type rather than a bare 403, so a client
/// can tell "verify your email first" from "not allowed" and send the owner to
/// the verification page.
/// </summary>
public static class VerifiedEmail
{
	public const string Code = "email_not_verified";

	public const string ProblemType = "https://sto.cash/problems/email-not-verified";

	public static RouteHandlerBuilder RequireVerifiedEmail(this RouteHandlerBuilder builder) =>
		builder.AddEndpointFilter(
			static async (context, next) =>
				context.HttpContext.User.IsEmailVerified()
					? await next(context)
					: TypedResults.Problem(
						title: "Verify your email address first.",
						detail: "Creating requests and accounts takes a verified address.",
						statusCode: StatusCodes.Status403Forbidden,
						type: ProblemType,
						extensions: new Dictionary<string, object?> { ["code"] = Code }
					)
		);
}
