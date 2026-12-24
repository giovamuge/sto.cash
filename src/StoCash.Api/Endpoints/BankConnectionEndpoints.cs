using System.Security.Claims;
using StoCash.Api.Authentication;
using StoCash.Api.Contracts;
using StoCash.Application.Banking;
using StoCash.Application.Plans;

namespace StoCash.Api.Endpoints;

/// <summary>
/// Bank accounts read as evidence (docs/PRODUCT.md §4), through a PSD2
/// consent the owner gives at their own bank. Read-only: nothing here can
/// move money. The callback is anonymous for the same reason Gmail's is —
/// the bank sends the browser back without a StoCash credential — and the
/// single-use state says who asked; the console receives the browser and
/// calls it server-side.
/// </summary>
public static partial class BankConnectionEndpoints
{
	public static IEndpointRouteBuilder MapBankConnectionEndpoints(this IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/bank-connections")
			.WithTags("Bank Connections")
			.RequireAuthorization()
			.RequireScope(ApiScopes.Accounts)
			.AddEndpointFilter(BankUnavailableAsync);

		group.MapGet("/", ListAsync);
		group.MapGet("/institutions", InstitutionsAsync);
		group.MapPost("/authorize", AuthorizeAsync);
		group
			.MapGet("/callback", CallbackAsync)
			.AllowAnonymous()
			.RequireRateLimiting(ExternalAuthEndpoints.RateLimitPolicy);
		group.MapDelete("/{id:guid}", DisconnectAsync);
		return app;
	}

	private static async Task<IResult> ListAsync(
		ClaimsPrincipal principal,
		BankConnectionService banks,
		CancellationToken cancellationToken
	)
	{
		var connections = await banks.ListAsync(principal.RequireUserId(), cancellationToken);
		return TypedResults.Ok(connections.Select(BankConnectionResponse.FromDomain).ToArray());
	}

	/// <summary>501 when this deployment has no bank feed: the clients then do not offer it.</summary>
	private static async Task<IResult> InstitutionsAsync(
		string? country,
		BankConnectionService banks,
		CancellationToken cancellationToken
	)
	{
		if (!banks.IsAvailable)
		{
			return NotConfigured();
		}

		var list = await banks.ListInstitutionsAsync(
			string.IsNullOrWhiteSpace(country) ? "IT" : country,
			cancellationToken
		);
		return TypedResults.Ok(list.Select(BankInstitutionResponse.FromApplication).ToArray());
	}

	private static async Task<IResult> AuthorizeAsync(
		BankAuthorizeRequest request,
		ClaimsPrincipal principal,
		BankConnectionService banks,
		PlanService plans,
		CancellationToken cancellationToken
	)
	{
		if (!banks.IsAvailable)
		{
			return NotConfigured();
		}

		if (!await plans.AllowsBankFeedAsync(principal.RequireUserId(), cancellationToken))
		{
			return PlanProblem.BankFeed();
		}

		var url = await banks.StartAsync(
			principal.RequireUserId(),
			request.Institution,
			request.Country,
			request.ReturnUrl,
			cancellationToken
		);
		return url is null
			? ApiProblem.Create(
				StatusCodes.Status400BadRequest,
				"unknown_institution",
				"No bank of that name in that country."
			)
			: TypedResults.Ok(new BankAuthorizeResponse(url));
	}

	private static async Task<IResult> DisconnectAsync(
		Guid id,
		ClaimsPrincipal principal,
		BankConnectionService banks,
		CancellationToken cancellationToken
	) =>
		await banks.DisconnectAsync(principal.RequireUserId(), id, cancellationToken)
			? TypedResults.NoContent()
			: TypedResults.NotFound();

	/// <summary>
	/// The feed reports every failure of Enable Banking, or of the bank behind
	/// it, as this one exception (IBankFeed): somebody else's outage, worth a
	/// retry, not a fault of ours.
	/// </summary>
	private static async ValueTask<object?> BankUnavailableAsync(
		EndpointFilterInvocationContext context,
		EndpointFilterDelegate next
	)
	{
		try
		{
			return await next(context);
		}
		catch (HttpRequestException)
		{
			return ApiProblem.Create(
				StatusCodes.Status503ServiceUnavailable,
				"bank_unavailable",
				"The bank service did not answer. Try again in a few minutes."
			);
		}
	}

	private static IResult NotConfigured() =>
		ApiProblem.Create(
			StatusCodes.Status501NotImplemented,
			"bank_not_configured",
			"Bank connection needs EnableBanking and Security__EncryptionKey."
		);
}
