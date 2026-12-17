using Microsoft.AspNetCore.Authorization;

namespace StoCash.Api.Authentication;

/// <summary>
/// What an API key may reach: one area of the API, to read or to change.
///
/// A scope is <c>{area}:read</c> or <c>{area}:write</c>; write does not imply
/// read, so a key that only creates payments cannot list them. A key with no
/// scope at all is unrestricted, and a session is never restricted — scopes
/// narrow keys, they do not gate the owner. Managing keys and the webhook
/// secret is for a session only (<see cref="SessionPolicy"/>): a leaked key,
/// however narrow, must not be able to mint a wider one.
///
/// Endpoints declare their area once per route group
/// (<see cref="RequireScope"/>): reads take the read scope, every other method
/// the write one.
/// </summary>
public static class ApiScopes
{
	public const string Payments = "payments";
	public const string Accounts = "accounts";
	public const string Mailboxes = "mailboxes";
	public const string Profile = "profile";

	/// <summary>Only a signed-in user's own session, never an API key.</summary>
	public const string SessionPolicy = "Session";

	private static readonly string[] Areas = [Payments, Accounts, Mailboxes, Profile];

	/// <summary>Every scope a key can be issued with.</summary>
	public static IReadOnlyList<string> All { get; } =
	[.. Areas.SelectMany(area => new[] { Read(area), Write(area) })];

	public static string Read(string area) => $"{area}:read";

	public static string Write(string area) => $"{area}:write";

	/// <summary>The scopes a key may be issued with that are not ones this API knows.</summary>
	public static IReadOnlyList<string> Unknown(IReadOnlyList<string>? scopes) =>
		[
			.. (scopes ?? [])
				.Select(scope => scope.Trim())
				.Where(scope =>
					scope.Length > 0 && !All.Contains(scope, StringComparer.OrdinalIgnoreCase)
				),
		];

	public static AuthorizationBuilder AddScopePolicies(this AuthorizationBuilder builder)
	{
		foreach (var scope in All)
		{
			builder.AddPolicy(
				scope,
				policy =>
					policy.RequireAssertion(context =>
						context.User.HasScope(scope) && TestMode.Permits(context)
					)
			);
		}

		return builder.AddPolicy(
			SessionPolicy,
			policy =>
				policy.RequireClaim(
					StoCashClaims.CredentialKind,
					nameof(Application.Identity.CredentialKind.Session)
				)
		);
	}

	/// <summary>
	/// Every endpoint of the group requires the area's read scope when it only
	/// reads (GET, HEAD) and its write scope otherwise. Applied last, once each
	/// endpoint's own methods are known.
	/// </summary>
	public static TBuilder RequireScope<TBuilder>(this TBuilder builder, string area)
		where TBuilder : IEndpointConventionBuilder
	{
		builder.Finally(endpoint =>
		{
			var methods =
				endpoint.Metadata.OfType<HttpMethodMetadata>().FirstOrDefault()?.HttpMethods ?? [];
			var reads =
				methods.Count > 0
				&& methods.All(method => HttpMethods.IsGet(method) || HttpMethods.IsHead(method));

			endpoint.Metadata.Add(new AuthorizeAttribute(reads ? Read(area) : Write(area)));
		});

		return builder;
	}
}
