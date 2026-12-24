using Microsoft.AspNetCore.Authorization;

namespace StoCash.Api.Authentication;

/// <summary>
/// What a test-mode API key may reach: the routes that opt in with
/// <see cref="AllowTestMode{TBuilder}"/>, and nothing else. Closed by default,
/// so a route added later is out of a test key's reach until someone decides
/// it belongs in it — the safe mistake to make.
/// </summary>
public static class TestMode
{
	public static TBuilder AllowTestMode<TBuilder>(this TBuilder builder)
		where TBuilder : IEndpointConventionBuilder => builder.WithMetadata(new TestModeAllowed());

	/// <summary>Whether this request may go on as far as test mode is concerned.</summary>
	public static bool Permits(AuthorizationHandlerContext context)
	{
		if (!context.User.IsTestMode())
		{
			return true;
		}

		var endpoint = context.Resource switch
		{
			HttpContext http => http.GetEndpoint(),
			Endpoint direct => direct,
			_ => null,
		};
		return endpoint?.Metadata.GetMetadata<TestModeAllowed>() is not null;
	}

	/// <summary>Every authorized route checks test mode, scoped or not.</summary>
	public static AuthorizationBuilder SetTestModeDefaultPolicy(
		this AuthorizationBuilder builder
	) =>
		builder.SetDefaultPolicy(
			new AuthorizationPolicyBuilder()
				.RequireAuthenticatedUser()
				.RequireAssertion(Permits)
				.Build()
		);

	private sealed class TestModeAllowed;
}
