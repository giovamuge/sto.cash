using StoCash.Api.Contracts;
using StoCash.Application.Banking;

namespace StoCash.Api.Endpoints;

/// <summary>The bank sending the browser back, with a code or without one.</summary>
public static partial class BankConnectionEndpoints
{
	private static async Task<IResult> CallbackAsync(
		string? code,
		string? state,
		string? error,
		BankConnectionService banks,
		CancellationToken cancellationToken
	)
	{
		// No code: the owner cancelled at the bank. Routine, not a fault.
		var outcome =
			error is { Length: > 0 } || code is not { Length: > 0 } || state is not { Length: > 0 }
				? await banks.DeclineAsync(state, cancellationToken)
				: await banks.CompleteAsync(code, state, cancellationToken);
		var status = outcome.Status switch
		{
			BankConnectStatus.Connected => "connected",
			BankConnectStatus.Rejected => "rejected",
			BankConnectStatus.Declined => "declined",
			BankConnectStatus.NotConfigured => "not_configured",
			_ => "invalid_state",
		};
		var body = new BankCallbackResponse(status, outcome.ReturnUrl, outcome.Accounts);
		return outcome.Status == BankConnectStatus.Connected
			? TypedResults.Ok(body)
			: TypedResults.BadRequest(body);
	}
}
