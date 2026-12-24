using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Api.Hosting;
using StoCash.Application.Identity;
using StoCash.Application.Payments;
using StoCash.Application.Plans;
using StoCash.Domain.Payments;

namespace StoCash.Api.Endpoints;

/// <summary>
/// Creating a payment, at most once per Idempotency-Key: a retry with the same
/// key and body gets the first payment back (200, Idempotent-Replayed: true);
/// the same key with a different body is refused (409), since answering it
/// with the old payment would hide the caller's bug.
/// </summary>
public static partial class PaymentEndpoints
{
	public const string IdempotencyHeader = "Idempotency-Key";
	public const string ReplayedHeader = "Idempotent-Replayed";

	private static async Task<IResult> CreateAsync(
		CreatePaymentRequest request,
		[FromHeader(Name = IdempotencyHeader)] string? idempotencyKey,
		HttpContext context,
		ClaimsPrincipal principal,
		PaymentService paymentService,
		UserProfileService profiles,
		PlanService plans,
		CancellationToken cancellationToken
	)
	{
		var userId = principal.RequireUserId();
		var test = principal.IsTestMode();
		var idempotency = idempotencyKey is null
			? null
			: new PaymentIdempotency(idempotencyKey, Fingerprint(request, test));

		if (idempotency is not null)
		{
			if (idempotency.Key.Length is 0 or > Payment.IdempotencyKeyMaxLength)
			{
				return ApiProblem.Invalid(
					$"An {IdempotencyHeader} is 1 to {Payment.IdempotencyKeyMaxLength} characters."
				);
			}

			var existing = await paymentService.FindByIdempotencyKeyAsync(
				userId,
				idempotency.Key,
				cancellationToken
			);
			if (existing is not null)
			{
				return Replay(existing, idempotency, context);
			}
		}

		// Test payments are not counted, so a plan never stops an integration
		// being built.
		if (!test && await plans.PaymentsLeftAsync(userId, cancellationToken) == 0)
		{
			return PlanProblem.PaymentsUsed();
		}

		// The callback is configured once in settings and inherited from there.
		// A per-payment URL still wins when one is sent, so an integration that
		// needs to route a particular payment elsewhere is not forced through
		// the account-wide setting.
		var callbackUrl = string.IsNullOrWhiteSpace(request.CallbackUrl)
			? await profiles.DefaultCallbackUrlAsync(userId, cancellationToken)
			: request.CallbackUrl;

		var created = await paymentService.TryCreateAsync(
			userId,
			request.Amount,
			request.Currency,
			request.ExpectedPayerIban,
			callbackUrl,
			request.PayoutAccountId,
			request.PayerName,
			request.Description,
			request.ToCollection(),
			idempotency,
			test,
			cancellationToken
		);

		if (!created.IsValid)
		{
			return ApiProblem.Invalid(created.Problem);
		}

		// A concurrent request with the same key may have saved first.
		return idempotency is not null && !created.Value!.IsSameRequest(idempotency.Fingerprint)
			? Reused(idempotency)
			: TypedResults.Created(
				$"/payments/{created.Value!.Id}",
				PaymentResponse.FromDomain(created.Value)
			);
	}

	private static IResult Replay(
		Payment existing,
		PaymentIdempotency idempotency,
		HttpContext context
	)
	{
		if (!existing.IsSameRequest(idempotency.Fingerprint))
		{
			return Reused(idempotency);
		}

		context.Response.Headers[ReplayedHeader] = "true";
		return TypedResults.Ok(PaymentResponse.FromDomain(existing));
	}

	private static IResult Reused(PaymentIdempotency idempotency) =>
		ApiProblem.Conflict(
			"idempotency_key_reused",
			$"The {IdempotencyHeader} '{idempotency.Key}' was already used with a different request."
		);

	/// <summary>
	/// A digest of the request as the API read it, so formatting and key order
	/// do not count, and of its mode: one key used by a live and a test
	/// credential is a reused key, never a replay across modes.
	/// </summary>
	private static string Fingerprint(CreatePaymentRequest request, bool test) =>
		Convert.ToHexStringLower(
			SHA256.HashData([
				.. JsonSerializer.SerializeToUtf8Bytes(
					request with
					{
						Metadata = request.Metadata is null
							? null
							: new Dictionary<string, string>(
								request.Metadata.OrderBy(pair => pair.Key, StringComparer.Ordinal)
							),
					},
					StoCashJsonContext.Default.CreatePaymentRequest
				),
				test ? (byte)1 : (byte)0,
			])
		);
}
