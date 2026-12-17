using System.Net;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Json;

namespace StoCash.Mobile.Client;

/// <summary>
/// Bank accounts read as evidence, through a consent the owner gives on their
/// bank's own screen (PSD2, read-only).
/// </summary>
public sealed partial class StoCashApiClient
{
	public Task<IReadOnlyList<BankConnectionResponse>> ListBankConnectionsAsync(
		CancellationToken cancellationToken = default
	) =>
		GetAsync(
			"/bank-connections",
			StoCashJsonContext.Default.IReadOnlyListBankConnectionResponse,
			cancellationToken
		);

	/// <summary>The banks of a country, or null when this server has no bank feed (501).</summary>
	public async Task<IReadOnlyList<BankInstitutionResponse>?> ListBankInstitutionsAsync(
		string country,
		CancellationToken cancellationToken = default
	)
	{
		try
		{
			return await GetAsync(
					$"/bank-connections/institutions?country={Uri.EscapeDataString(country)}",
					StoCashJsonContext.Default.IReadOnlyListBankInstitutionResponse,
					cancellationToken
				)
				.ConfigureAwait(false);
		}
		catch (ApiException ex) when (ex.Status == HttpStatusCode.NotImplemented)
		{
			return null;
		}
	}

	/// <summary>The bank's consent page, to open in the system's authentication session.</summary>
	public Task<BankAuthorizeResponse> AuthorizeBankAsync(
		BankAuthorizeRequest request,
		CancellationToken cancellationToken = default
	) =>
		WriteAsync(
			HttpMethod.Post,
			"/bank-connections/authorize",
			request,
			StoCashJsonContext.Default.BankAuthorizeRequest,
			StoCashJsonContext.Default.BankAuthorizeResponse,
			cancellationToken
		);

	public Task DisconnectBankAsync(Guid id, CancellationToken cancellationToken = default) =>
		CommandAsync(HttpMethod.Delete, $"/bank-connections/{id}", null, cancellationToken);
}
