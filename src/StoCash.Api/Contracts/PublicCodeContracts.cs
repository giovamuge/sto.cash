using StoCash.Application.Codes;
using StoCash.Domain.Codes;

namespace StoCash.Api.Contracts;

/// <summary>
/// What a visitor to a code link is shown: the price and whose it is. Built
/// by hand, like <see cref="PublicPaymentResponse"/>, so nothing the owner
/// sees (limits, counts, accounts) reaches an anonymous caller by default.
/// </summary>
public sealed record PublicCodeResponse(
	string DisplayName,
	string Code,
	string Title,
	decimal Amount,
	string Currency,
	int MaxQuantity,
	CodeAvailability Availability
)
{
	public static PublicCodeResponse FromDomain(PublicCode found) =>
		new(
			found.Profile.DisplayName,
			found.Code.Code,
			found.Code.Title,
			found.Code.Amount,
			found.Code.Currency,
			found.Code.MaxQuantity,
			found.Availability
		);
}

/// <summary>Labels a visitor's link carries; none of them sets an amount or an account.</summary>
/// <param name="Reference">The integrator's own id (order, form response); the same one returns the same payment.</param>
public sealed record RequestCodePaymentRequest(
	string? Reference = null,
	string? Name = null,
	string? Email = null,
	int Quantity = 1
)
{
	public CodePaymentRequest ToRequest() => new(Reference, Name, Email, Quantity);
}

/// <summary>The token of the payer page to go to: <c>/pay/{token}</c>.</summary>
public sealed record CodePaymentResponse(string Token);
