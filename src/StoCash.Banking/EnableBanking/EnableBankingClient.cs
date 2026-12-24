using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Microsoft.Extensions.Options;
using StoCash.Application.Abstractions;
using StoCash.Application.Banking;
using StoCash.Banking.Configuration;

namespace StoCash.Banking.EnableBanking;

/// <summary>
/// <see cref="IBankFeed"/> over Enable Banking's account information API,
/// ported from fine's client (src/bank/client.rs). Only the AIS endpoints
/// exist here — banks, consent, sessions, transactions — so nothing in this
/// assembly can initiate a payment.
///
/// A failure reaches the caller as <see cref="HttpRequestException"/>,
/// whatever its cause (refusal, timeout, an answer that does not parse), so
/// the sync job has one thing to catch and one account cannot stop the rest.
/// </summary>
internal sealed partial class EnableBankingClient(
	HttpClient http,
	RequestSigner signer,
	IOptions<EnableBankingOptions> options
) : IBankFeed
{
	public bool IsConfigured => options.Value.IsConfigured;

	public async Task<IReadOnlyList<BankInstitution>> ListInstitutionsAsync(
		string country,
		CancellationToken cancellationToken = default
	)
	{
		var list = await SendAsync(
			HttpMethod.Get,
			$"aspsps?country={Uri.EscapeDataString(country)}&psu_type=personal",
			null,
			EnableBankingJsonContext.Default.AspspList,
			cancellationToken
		);
		return list
			.Aspsps.Where(bank => bank.PsuTypes is null || bank.PsuTypes.Contains("personal"))
			.Select(bank => new BankInstitution(
				bank.Name,
				bank.Country,
				bank.MaximumConsentValidity is { } seconds ? (int)(seconds / 86400) : null
			))
			.ToList();
	}

	public async Task<string> StartConsentAsync(
		BankInstitution institution,
		DateTimeOffset validUntil,
		string redirectUrl,
		string state,
		CancellationToken cancellationToken = default
	)
	{
		var request = new AuthRequest(
			new AuthAccess(
				validUntil.UtcDateTime.ToString(
					"yyyy-MM-ddTHH:mm:ss'Z'",
					CultureInfo.InvariantCulture
				)
			),
			new AuthAspsp(institution.Name, institution.Country),
			state,
			redirectUrl,
			"personal"
		);
		var response = await SendAsync(
			HttpMethod.Post,
			"auth",
			JsonContent.Create(request, EnableBankingJsonContext.Default.AuthRequest),
			EnableBankingJsonContext.Default.AuthResponse,
			cancellationToken
		);
		return response.Url;
	}
}
