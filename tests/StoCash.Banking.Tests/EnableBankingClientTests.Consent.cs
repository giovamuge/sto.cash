using System.Net;

namespace StoCash.Banking.Tests;

/// <summary>The consent, the session it opens, and the scripted server.</summary>
public sealed partial class EnableBankingClientTests
{
	[Fact]
	public async Task Opening_a_session_lists_its_accounts()
	{
		Answer(
			"""{"session_id":"s-1","accounts":[{"uid":"u-1","account_id":{"iban":"IT60X0542811101000000123456"},"name":"Conto","currency":"EUR"}],"access":{"valid_until":"2026-07-01T00:00:00Z"},"aspsp":{"name":"Intesa Sanpaolo","country":"IT"}}"""
		);

		var session = await _client.OpenSessionAsync("code");

		Assert.NotNull(session);
		Assert.Equal("s-1", session.SessionId);
		Assert.Equal("Intesa Sanpaolo", session.Institution.Name);
		Assert.Equal(new DateTimeOffset(2026, 7, 1, 0, 0, 0, TimeSpan.Zero), session.ValidUntil);
		Assert.Equal("IT60X0542811101000000123456", Assert.Single(session.Accounts).Iban);
	}

	[Fact]
	public async Task A_code_the_bank_refuses_opens_nothing()
	{
		Answer("""{"message":"invalid code"}""", HttpStatusCode.UnprocessableEntity);

		Assert.Null(await _client.OpenSessionAsync("code"));
	}

	[Fact]
	public async Task The_consent_asks_for_personal_accounts_until_the_given_day()
	{
		Answer("""{"url":"https://bank.test/consent"}""");

		var url = await _client.StartConsentAsync(
			new BankInstitution("Intesa Sanpaolo", "IT", null),
			new DateTimeOffset(2026, 7, 1, 0, 0, 0, TimeSpan.Zero),
			"https://sto.cash/accounts/bank/callback",
			"bc_state"
		);

		Assert.Equal("https://bank.test/consent", url);
		var body = _bodies[0]!;
		Assert.Contains("\"valid_until\":\"2026-07-01T00:00:00Z\"", body);
		Assert.Contains("\"psu_type\":\"personal\"", body);
		Assert.Contains("\"state\":\"bc_state\"", body);
	}

	private static byte[] Base64Url(string text)
	{
		var padded = text.Replace('-', '+').Replace('_', '/');
		return Convert.FromBase64String(
			padded.PadRight(padded.Length + ((4 - (padded.Length % 4)) % 4), '=')
		);
	}

	private sealed class Handler(EnableBankingClientTests test) : HttpMessageHandler
	{
		protected override async Task<HttpResponseMessage> SendAsync(
			HttpRequestMessage request,
			CancellationToken cancellationToken
		)
		{
			test._bodies.Add(
				request.Content is null
					? null
					: await request.Content.ReadAsStringAsync(cancellationToken)
			);

			test._requests.Add(request);
			var (status, body) = test._answers.Dequeue();
			return new HttpResponseMessage(status) { Content = new StringContent(body) };
		}
	}
}
