using System.Collections.Frozen;

namespace StoCash.Domain.Profiles;

/// <summary>
/// The name in a public profile link — <c>sto.cash/mario-rossi</c>.
///
/// It sits at the root of the site, so it shares a namespace with every page
/// of the application. The reserved list is therefore not cosmetic: a slug
/// named "payments" would be shadowed by the console, or worse, shadow it.
/// The web proxy keeps its own copy of the application's routes and a test
/// there fails if a page is added without being reserved here.
/// </summary>
public static class ProfileSlug
{
	public const int MinLength = 3;
	public const int MaxLength = 32;

	private static readonly FrozenSet<string> Reserved = FrozenSet.ToFrozenSet(
		[
			"admin",
			"api",
			"app",
			"auth",
			"banks",
			"email",
			"help",
			"inbox",
			"link",
			"login",
			"logout",
			"mailboxes",
			"new",
			"pay",
			"payments",
			"payout-methods",
			"privacy",
			"review",
			"settings",
			"signin",
			"signup",
			"static",
			"stocash",
			"support",
			"terms",
			"u",
			"verify-email",
			"forgot-password",
			"reset-password",
			"www",
		],
		StringComparer.Ordinal
	);

	/// <summary>Lower-cased and trimmed, or null when it cannot be a slug.</summary>
	public static string? Normalize(string? value)
	{
		var slug = value?.Trim().ToLowerInvariant();
		return slug is not null && IsValid(slug) ? slug : null;
	}

	/// <summary>
	/// Letters, digits and single inner dashes: what survives being typed on
	/// a phone, read aloud, and pasted into a chat without being mangled.
	/// </summary>
	public static bool IsValid(ReadOnlySpan<char> slug)
	{
		if (slug.Length is < MinLength or > MaxLength || slug[0] == '-' || slug[^1] == '-')
		{
			return false;
		}

		for (var index = 0; index < slug.Length; index++)
		{
			var character = slug[index];
			var allowed = character is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '-';
			if (!allowed || (character == '-' && slug[index - 1] == '-'))
			{
				return false;
			}
		}

		return !Reserved.GetAlternateLookup<ReadOnlySpan<char>>().Contains(slug);
	}
}
