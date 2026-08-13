/**
 * Narrows a caller-supplied redirect target to somewhere on this site.
 *
 * Sign-in carries a `next` parameter so a user who was bounced to the login
 * page lands back where they were headed. That parameter is attacker-supplied:
 * without this, a link beginning with a real sto.cash URL could end anywhere,
 * which is the classic open-redirect used to make a phishing page look
 * legitimate.
 *
 * Only a site-relative path survives. `//evil.example` is rejected too: the
 * browser reads a protocol-relative URL as absolute, so checking for a leading
 * slash alone is not enough.
 */
export function safeRedirectPath(
	value: unknown,
	fallback = "/",
): string {
	if (typeof value !== "string" || value.length === 0) {
		return fallback
	}

	if (!value.startsWith("/") || value.startsWith("//")) {
		return fallback
	}

	// A backslash is normalized to a forward slash by some browsers, so
	// "/\evil.example" would escape the origin the same way "//" does.
	if (value.startsWith("/\\")) {
		return fallback
	}

	return value
}
