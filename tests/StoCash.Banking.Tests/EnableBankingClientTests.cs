using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace StoCash.Banking.Tests;

/// <summary>Enable Banking's API as the client speaks it, against a scripted server.</summary>
public sealed partial class EnableBankingClientTests : IDisposable
{
	private readonly RSA _key = RSA.Create(2048);
	private readonly List<HttpRequestMessage> _requests = [];
	private readonly List<string?> _bodies = [];
	private readonly Queue<(HttpStatusCode Status, string Body)> _answers = new();
	private readonly RequestSigner _signer;
	private readonly EnableBankingClient _client;

	public EnableBankingClientTests()
	{
		var options = Options.Create(
			new EnableBankingOptions
			{
				ApplicationId = "app-1",
				// As an env file carries it: one line, breaks written as \n.
				PrivateKey = _key.ExportPkcs8PrivateKeyPem().Replace("\n", "\\n"),
			}
		);
		_signer = new RequestSigner(options, TimeProvider.System);
		var http = new HttpClient(new Handler(this)) { BaseAddress = new Uri("https://api.test/") };
		_client = new EnableBankingClient(http, _signer, options);
	}

	public void Dispose()
	{
		_signer.Dispose();
		_key.Dispose();
	}

	private void Answer(string body, HttpStatusCode status = HttpStatusCode.OK) =>
		_answers.Enqueue((status, body));

	private const string Credit =
		"""{"credit_debit_indicator":"CRDT","transaction_amount":{"amount":"5"},"booking_date":"2026-01-10"}""";

	[Fact]
	public async Task Every_request_carries_a_token_signed_with_the_applications_key()
	{
		Answer(
			"""{"aspsps":[{"name":"Intesa Sanpaolo","country":"IT","psu_types":["personal","business"],"maximum_consent_validity":15552000}]}"""
		);

		var banks = await _client.ListInstitutionsAsync("IT");

		Assert.Equal(new BankInstitution("Intesa Sanpaolo", "IT", 180), Assert.Single(banks));
		var token = _requests[0].Headers.Authorization!.Parameter!.Split('.');
		var header = Encoding.UTF8.GetString(Base64Url(token[0]));
		Assert.Contains("\"kid\":\"app-1\"", header);
		Assert.Contains("\"alg\":\"RS256\"", header);
		Assert.Contains(
			"\"aud\":\"api.enablebanking.com\"",
			Encoding.UTF8.GetString(Base64Url(token[1]))
		);
		Assert.True(
			_key.VerifyData(
				Encoding.ASCII.GetBytes($"{token[0]}.{token[1]}"),
				Base64Url(token[2]),
				HashAlgorithmName.SHA256,
				RSASignaturePadding.Pkcs1
			)
		);
	}

	[Fact]
	public async Task Pages_are_followed_and_a_repeated_key_stops_the_pager()
	{
		Answer($$"""{"transactions":[{{Credit}}],"continuation_key":"k1"}""");
		Answer($$"""{"transactions":[{{Credit}}],"continuation_key":"k1"}""");

		var read = await _client.ReadCreditsAsync("uid/1", new DateOnly(2026, 1, 5));

		Assert.Equal(2, read.Credits.Count);
		Assert.Equal(2, _requests.Count);
		Assert.Equal(
			"/accounts/uid%2F1/transactions?date_from=2026-01-05",
			_requests[0].RequestUri!.PathAndQuery
		);
		Assert.EndsWith("&continuation_key=k1", _requests[1].RequestUri!.PathAndQuery);
	}

	[Theory]
	[InlineData(HttpStatusCode.Unauthorized, """{"message":"Session expired"}""")]
	[InlineData(HttpStatusCode.Forbidden, """{"error":"REVOKED_SESSION"}""")]
	public async Task A_session_the_bank_ended_reads_as_ended(HttpStatusCode status, string body)
	{
		Answer(body, status);

		Assert.True((await _client.ReadCreditsAsync("uid", new DateOnly(2026, 1, 1))).ConsentEnded);
	}

	/// <summary>An inactive application is the operator's to fix: it must not disconnect every owner.</summary>
	[Theory]
	[InlineData(HttpStatusCode.Unauthorized, """{"message":"Application is not active"}""")]
	[InlineData(HttpStatusCode.InternalServerError, "oops")]
	[InlineData(HttpStatusCode.OK, "not json")]
	public async Task Any_other_failure_is_a_request_error(HttpStatusCode status, string body)
	{
		Answer(body, status);

		await Assert.ThrowsAnyAsync<HttpRequestException>(() =>
			_client.ReadCreditsAsync("uid", new DateOnly(2026, 1, 1))
		);
	}
}
