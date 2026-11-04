using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Application.Abstractions;
using StoCash.Application.Messaging;
using StoCash.Application.NotificationSources;
using StoCash.Application.Reconciliation;
using StoCash.Application.Webhooks;
using StoCash.Email.Ingestion;
using StoCash.Infrastructure.Persistence;
using StoCash.Infrastructure.Persistence.Auth;

namespace StoCash.Api.Endpoints;

/// <summary>
/// Endpoints that exist only to exercise the system without real mail
/// infrastructure. They are mapped exclusively in the Development environment
/// and must never be enabled in production configuration.
/// </summary>
public static partial class DevelopmentEndpoints
{
	public static IEndpointRouteBuilder MapDevelopmentEndpoints(
		this IEndpointRouteBuilder app,
		TimeProvider timeProvider
	)
	{
		var email = app.MapGroup("/dev/email").WithTags("Dev - Email simulation");

		email.MapPost(
			"/simulate",
			async (
				SimulateEmailRequest request,
				IEmailReceiver receiver,
				NotificationSourceResolver sourceResolver,
				EmailIngestionPipeline pipeline,
				PaymentCallbackDelivery callbacks
			) =>
				await SimulateAsync(
					request,
					receiver,
					sourceResolver,
					pipeline,
					callbacks,
					timeProvider
				)
		);

		email.MapPost("/send-test", SendTestAsync);

		app.MapGet("/dev/connected-mailboxes/{id:guid}/verification-code", GetVerificationCodeAsync)
			.WithTags("Dev - Connected mailboxes");

		app.MapPost("/dev/auth/me/verify-email", VerifyMyEmailAsync)
			.WithTags("Dev - Auth")
			.RequireAuthorization();

		return app;
	}

	/// <summary>
	/// Proves the caller's address without the emailed link, so a scripted
	/// run (the Postman collection) can create requests, which take a
	/// verified address. Development only, like everything in this file.
	/// </summary>
	private static async Task<IResult> VerifyMyEmailAsync(
		ClaimsPrincipal principal,
		UserStore users,
		TimeProvider clock,
		CancellationToken cancellationToken
	)
	{
		var user = await users.FindByIdAsync(principal.RequireUserId(), cancellationToken);
		if (user is null)
		{
			return TypedResults.NotFound();
		}

		if (user.TryVerifyEmail(user.Email, clock.GetUtcNow()))
		{
			await users.UpdateAsync(user, cancellationToken);
		}

		return TypedResults.NoContent();
	}

	private static async Task<IResult> GetVerificationCodeAsync(Guid id, StoCashDbContext db)
	{
		var mailbox = await db.ConnectedMailboxes.SingleOrDefaultAsync(candidate =>
			candidate.Id == id
		);

		return mailbox?.VerificationCode is null
			? TypedResults.NotFound()
			: TypedResults.Ok(new { verificationCode = mailbox.VerificationCode });
	}
}
