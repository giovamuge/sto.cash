using System.Net;
using System.Net.Http.Json;
using StoCash.Api.Authentication;
using static StoCash.Tests.AuthTestClient;

namespace StoCash.Tests;

/// <summary>
/// Creating anything that involves money takes a verified address; looking
/// around does not.
/// </summary>
public sealed class VerifiedEmailTests(StoCashHostFactory factory)
	: IClassFixture<StoCashHostFactory>
{
	[Theory]
	[InlineData("/payments")]
	[InlineData("/payout-accounts")]
	[InlineData("/schedules")]
	public async Task An_unverified_account_cannot_create_and_is_told_why(string path)
	{
		var client = factory.CreateClient();
		var session = await UnverifiedSessionAsync(client);

		var response = await SendAsync(client, HttpMethod.Post, path, session, new { });

		Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
		var problem = await response.Content.ReadFromJsonAsync<ProblemPayload>();
		Assert.Equal(VerifiedEmail.ProblemType, problem!.Type);
		Assert.Equal(VerifiedEmail.Code, problem.Code);
	}

	[Fact]
	public async Task An_unverified_account_can_still_read()
	{
		var client = factory.CreateClient();
		var session = await UnverifiedSessionAsync(client);

		var response = await SendAsync(client, HttpMethod.Get, "/payments", session);

		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
	}

	private sealed record ProblemPayload(string Type, string Code);
}
