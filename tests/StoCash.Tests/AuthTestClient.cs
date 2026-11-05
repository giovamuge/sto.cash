using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace StoCash.Tests;

/// <summary>
/// The sign-up and bearer-header plumbing every credential test needs, kept in
/// one place so the tests themselves read as the behaviour they assert.
/// </summary>
internal static class AuthTestClient
{
	internal const string Password = "correct horse battery staple";

	internal static string UniqueEmail() => $"anna-{Guid.NewGuid():N}@example.com";

	internal static async Task RegisterAsync(HttpClient client, string email)
	{
		var response = await client.PostAsJsonAsync(
			"/auth/register",
			new
			{
				email,
				password = Password,
				displayName = "Anna",
			}
		);

		response.EnsureSuccessStatusCode();
	}

	/// <summary>
	/// Signs up a brand-new account, follows its verification link — creating
	/// requests and accounts takes a verified address — and returns its
	/// session token.
	/// </summary>
	internal static async Task<string> SignedInSessionAsync(
		HttpClient client,
		StoCashHostFactory factory
	)
	{
		var email = UniqueEmail();
		await RegisterAsync(client, email);
		var verified = await client.GetAsync(
			$"/auth/verify-email?token={ExtractVerificationToken(factory, email)}"
		);
		verified.EnsureSuccessStatusCode();
		return await SignInAsync(client, email);
	}

	/// <summary>A brand-new account that has not followed its verification link.</summary>
	internal static async Task<string> UnverifiedSessionAsync(HttpClient client)
	{
		var email = UniqueEmail();
		await RegisterAsync(client, email);
		return await SignInAsync(client, email);
	}

	internal static async Task<string> SignInAsync(HttpClient client, string email)
	{
		var response = await client.PostAsJsonAsync(
			"/auth/sign-in",
			new { email, password = Password }
		);
		response.EnsureSuccessStatusCode();

		var payload = await response.Content.ReadFromJsonAsync<SignInPayload>();
		return payload!.Token;
	}

	/// <summary>
	/// Note this awaits inside the using block rather than returning the task:
	/// disposing the request also disposes its content, so handing the task
	/// back first tears the body out from under the send in flight.
	/// </summary>
	internal static async Task<HttpResponseMessage> SendAsync(
		HttpClient client,
		HttpMethod method,
		string path,
		string credential,
		object? body = null
	)
	{
		using var request = new HttpRequestMessage(method, path);
		request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", credential);

		if (body is not null)
		{
			request.Content = JsonContent.Create(body);
		}

		return await client.SendAsync(request);
	}

	/// <summary>
	/// Pulls the verification token out of the message that would have been
	/// emailed, which is how a test stands in for the user clicking the link.
	/// </summary>
	internal static string ExtractVerificationToken(StoCashHostFactory factory, string email)
	{
		var body = factory.Emails.SentMessages.Last(message => message.To == email).Body;
		var start = body.IndexOf("token=", StringComparison.Ordinal) + "token=".Length;
		var end = body.IndexOfAny([' ', '\n', '\r'], start);

		return end < 0 ? body[start..] : body[start..end];
	}

	internal sealed record UserPayload(Guid Id, string Email, bool EmailVerified);

	internal sealed record SignInPayload(string Token);
}
