using System.Security.Claims;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Application.NotificationSources;

namespace StoCash.Api.Endpoints;

/// <summary>
/// Whether payments into an account are noticed automatically. Detection is a
/// property of the account the owner sees; the bank's source behind it is
/// found or registered on the chosen mailbox, and shared with any other
/// account at the same bank there.
/// </summary>
public static partial class PayoutAccountEndpoints
{
	private static void MapDetection(RouteGroupBuilder group)
	{
		group.MapPut("/{id:guid}/detection", EnableDetectionAsync);
		group.MapDelete("/{id:guid}/detection", DisableDetectionAsync);
	}

	private static async Task<IResult> EnableDetectionAsync(
		Guid id,
		EnableDetectionRequest request,
		ClaimsPrincipal principal,
		AccountDetectionService detection,
		CancellationToken cancellationToken
	)
	{
		try
		{
			var account = await detection.EnableAsync(
				principal.RequireUserId(),
				id,
				request.ConnectedMailboxId,
				new DetectionSender(
					request.DisplayName,
					request.SenderPattern,
					request.ContentKeywords,
					request.AmountLabel,
					request.IbanLabel,
					request.DebtorLabel
				),
				cancellationToken
			);

			return account is null
				? TypedResults.NotFound()
				: TypedResults.Ok(PayoutAccountResponse.FromDomain(account));
		}
		catch (ArgumentException ex)
		{
			return TypedResults.BadRequest(new { error = ex.Message });
		}
	}

	private static async Task<IResult> DisableDetectionAsync(
		Guid id,
		ClaimsPrincipal principal,
		AccountDetectionService detection,
		CancellationToken cancellationToken
	) =>
		await detection.DisableAsync(principal.RequireUserId(), id, cancellationToken)
			? TypedResults.NoContent()
			: TypedResults.NotFound();
}
