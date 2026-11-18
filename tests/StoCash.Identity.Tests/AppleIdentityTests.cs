using System.Buffers.Text;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace StoCash.Identity.Tests;

/// <summary>
/// Sign in with Apple: the client secret StoCash signs for itself, the form
/// POST Apple answers with, and the identity token's own checks — a token
/// minted for another app, or one that has expired, signs nobody in.
/// </summary>
public sealed class AppleIdentityTests : IDisposable
{
	private const string ClientId = "cash.sto.signin";
	private readonly ECDsa _key = ECDsa.Create(ECCurve.NamedCurves.nistP256);

	[Fact]
	public void The_authorization_url_asks_for_the_email_and_a_form_post()
	{
		var url = Provider(new Recorder("{}"))
			.BuildAuthorizationUrl("st", "challenge", "https://sto.cash/cb");
		var query = Uri.UnescapeDataString(new Uri(url).Query);

		Assert.StartsWith(
			"https://appleid.apple.com/auth/authorize?",
			url,
			StringComparison.Ordinal
		);
		Assert.Contains("response_mode=form_post", query, StringComparison.Ordinal);
		Assert.Contains("scope=name email", query, StringComparison.Ordinal);
		Assert.Contains($"client_id={ClientId}", query, StringComparison.Ordinal);
		Assert.DoesNotContain("code_challenge", query, StringComparison.Ordinal);
	}

	[Fact]
	public async Task The_client_secret_is_an_es256_jwt_signed_with_the_configured_key()
	{
		var recorder = new Recorder(TokenResponse(Claims()));
		await Provider(recorder).ExchangeCodeAsync("code", "verifier", "https://sto.cash/cb");

		var secret = recorder.Form["client_secret"];
		var parts = secret.Split('.');
		using var header = JsonDocument.Parse(Base64Url.DecodeFromChars(parts[0]));
		using var payload = JsonDocument.Parse(Base64Url.DecodeFromChars(parts[1]));

		Assert.Equal("ES256", header.RootElement.GetProperty("alg").GetString());
		Assert.Equal("KEY123", header.RootElement.GetProperty("kid").GetString());
		Assert.Equal("TEAM123", payload.RootElement.GetProperty("iss").GetString());
		Assert.Equal(ClientId, payload.RootElement.GetProperty("sub").GetString());
		Assert.Equal(
			"https://appleid.apple.com",
			payload.RootElement.GetProperty("aud").GetString()
		);
		Assert.True(
			_key.VerifyData(
				Encoding.ASCII.GetBytes($"{parts[0]}.{parts[1]}"),
				Base64Url.DecodeFromChars(parts[2]),
				HashAlgorithmName.SHA256
			)
		);
	}

	[Fact]
	public async Task A_verified_address_reads_as_verified_whether_apple_sends_a_string_or_a_boolean()
	{
		var asString = await ExchangeAsync(Claims(verified: "\"true\""));
		var asBoolean = await ExchangeAsync(Claims(verified: "true"));
		var unverified = await ExchangeAsync(Claims(verified: "\"false\""));

		Assert.Equal(
			new ExternalIdentity(
				AuthProvider.Apple,
				"001.abc",
				"anna@privaterelay.appleid.com",
				true,
				null
			),
			asString
		);
		Assert.True(asBoolean!.Value.EmailVerified);
		Assert.False(unverified!.Value.EmailVerified);
	}

	[Theory]
	[InlineData("another.app", "https://appleid.apple.com", 600)]
	[InlineData(ClientId, "https://evil.example", 600)]
	[InlineData(ClientId, "https://appleid.apple.com", -60)]
	public async Task A_token_for_another_audience_issuer_or_already_expired_is_refused(
		string audience,
		string issuer,
		int expiresInSeconds
	)
	{
		Assert.Null(
			await ExchangeAsync(
				Claims(audience: audience, issuer: issuer, expiresIn: expiresInSeconds)
			)
		);
	}

	[Theory]
	[InlineData("pem")]
	[InlineData("pem on one line")]
	[InlineData("base64 body")]
	public async Task The_key_is_read_as_a_pem_or_as_its_base64_body(string form)
	{
		var key = form switch
		{
			"pem" => _key.ExportPkcs8PrivateKeyPem(),
			"pem on one line" => _key.ExportPkcs8PrivateKeyPem().Replace("\n", "\\n"),
			_ => Convert.ToBase64String(_key.ExportPkcs8PrivateKey()),
		};

		var identity = await Provider(new Recorder(TokenResponse(Claims())), key)
			.ExchangeCodeAsync("code", "v", "https://sto.cash/cb");

		Assert.NotNull(identity);
	}

	private Task<ExternalIdentity?> ExchangeAsync(string claims) =>
		Provider(new Recorder(TokenResponse(claims)))
			.ExchangeCodeAsync("code", "v", "https://sto.cash/cb");

	private AppleAuthProvider Provider(Recorder recorder, string? privateKey = null) =>
		new(
			new HttpClient(recorder),
			Microsoft.Extensions.Options.Options.Create(
				new OAuthOptions
				{
					Apple = new AppleSignInCredentials
					{
						ClientId = ClientId,
						TeamId = "TEAM123",
						KeyId = "KEY123",
						PrivateKey = privateKey ?? _key.ExportPkcs8PrivateKeyPem(),
					},
				}
			),
			TimeProvider.System
		);

	private static string Claims(
		string verified = "\"true\"",
		string audience = ClientId,
		string issuer = "https://appleid.apple.com",
		int expiresIn = 600
	) =>
		$$"""
			{"iss":"{{issuer}}","aud":"{{audience}}","exp":{{DateTimeOffset.UtcNow.AddSeconds(
				expiresIn
			).ToUnixTimeSeconds()}},
			"sub":"001.abc","email":"anna@privaterelay.appleid.com","email_verified":{{verified}}}
			""";

	/// <summary>An unsigned token: the adapter reads it off its own TLS connection, as for Google.</summary>
	private static string TokenResponse(string claims)
	{
		var token =
			$"{Base64Url.EncodeToString("""{"alg":"none"}"""u8)}.{Base64Url.EncodeToString(Encoding.UTF8.GetBytes(claims))}.sig";
		return $$"""{"id_token":"{{token}}"}""";
	}

	public void Dispose() => _key.Dispose();

	/// <summary>Reads the form while the request is alive: the adapter disposes it afterwards.</summary>
	private sealed class Recorder(string response) : HttpMessageHandler
	{
		public Dictionary<string, string> Form { get; } = [];

		protected override async Task<HttpResponseMessage> SendAsync(
			HttpRequestMessage request,
			CancellationToken cancellationToken
		)
		{
			var body = await request.Content!.ReadAsStringAsync(cancellationToken);
			foreach (var pair in body.Split('&'))
			{
				var (key, value) = (pair.Split('=')[0], pair.Split('=')[1]);
				Form[Uri.UnescapeDataString(key)] = Uri.UnescapeDataString(value.Replace('+', ' '));
			}

			return new HttpResponseMessage(HttpStatusCode.OK)
			{
				Content = new StringContent(response, Encoding.UTF8, "application/json"),
			};
		}
	}
}
