import "server-only"

/**
 * Where the StoCash API is, and how to address one resource on it. Everything
 * that calls the API — the authenticated client, the anonymous payer and
 * profile readers, the route handlers — builds its URL here, so the address
 * is configured in one place.
 */
const BASE_URL =
	process.env.STOCASH_API_URL ?? "http://localhost:5145"

export function apiUrl(path: string): string {
	return `${BASE_URL}${path}`
}

/**
 * A request path with every interpolated value percent-encoded, so an id is
 * one path segment whatever it contains. Unencoded, `fetch` resolves dot
 * segments: an id of "../auth/me" would turn a DELETE of one account into a
 * DELETE of the signed-in user.
 */
export function path(
	strings: TemplateStringsArray,
	...values: (string | number)[]
): string {
	return strings.reduce(
		(built, part, index) =>
			index === 0
				? part
				: built +
					encodeURIComponent(String(values[index - 1])) +
					part,
		"",
	)
}
